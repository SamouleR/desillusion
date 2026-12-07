// Régie de Désillusion (premier jet).
// - Reçoit les messages du casque en UDP (port 9050) : entrée dans une salle, découvertes du carnet...
// - Annonce sa présence sur le réseau (UDP 9051) pour que le casque trouve l'adresse du PC tout seul.
// - Envoie des commandes au casque (UDP 9052) : reset entre deux visiteurs, aller à une salle.
// - Sert les pages des projecteurs et de la régie (http://localhost:8080) et les met à jour en direct (WebSocket).
const http = require('http');
const fs = require('fs');
const path = require('path');
const dgram = require('dgram');
const os = require('os');
const { WebSocketServer } = require('ws');

const PORT_WEB = 8080, PORT_EVENTS = 9050, PORT_ANNONCE = 9051, PORT_CASQUE = 9052;
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.css': 'text/css',
  '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.mp3': 'audio/mpeg', '.ogg': 'audio/ogg', '.wav': 'audio/wav', '.mp4': 'video/mp4', '.json': 'application/json' };

// État partagé avec les pages
const etat = { casque: null, dernierMessage: null, salle: null, carnet: [], phase: 'noir', projecteurs: { 1: 'noir', 2: 'noir' } };

// --- Web : pages + médias ---
const serveur = http.createServer((req, res) => {
  let url = decodeURIComponent(req.url.split('?')[0]);
  if (url === '/') url = '/regie.html';
  if (url === '/medias.json') return listerMedias(res);
  const base = url.startsWith('/medias/') ? __dirname : path.join(__dirname, 'public');
  const fichier = path.normalize(path.join(base, url));
  if (!fichier.startsWith(__dirname)) { res.writeHead(403); return res.end(); }
  fs.readFile(fichier, (err, data) => {
    if (err) { res.writeHead(404); return res.end('introuvable'); }
    res.writeHead(200, { 'Content-Type': TYPES[path.extname(fichier).toLowerCase()] || 'application/octet-stream' });
    res.end(data);
  });
});

// Liste des médias par salle : medias/salle3/projecteur1.jpg, ambiance.mp3...
function listerMedias(res) {
  const out = {};
  const dossier = path.join(__dirname, 'medias');
  for (const salle of fs.existsSync(dossier) ? fs.readdirSync(dossier) : []) {
    const d = path.join(dossier, salle);
    if (fs.statSync(d).isDirectory()) out[salle] = fs.readdirSync(d);
  }
  res.writeHead(200, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify(out));
}

const wss = new WebSocketServer({ server: serveur });
function diffuser(msg) {
  const txt = JSON.stringify(msg);
  for (const c of wss.clients) if (c.readyState === 1) c.send(txt);
}
wss.on('connection', ws => {
  ws.send(JSON.stringify({ type: 'etat', etat }));
  ws.on('message', brut => {
    let m; try { m = JSON.parse(brut); } catch { return; }
    // Commandes venant de la page régie
    if (m.type === 'projecteur') { etat.projecteurs[m.n] = m.mode; diffuser(m); }
    else if (m.type === 'phase') { etat.phase = m.phase; diffuser(m); }
    else if (m.type === 'salle') { etat.salle = m.salle; diffuser({ type: 'salle', salle: m.salle }); }
    else if (m.type === 'casque') envoyerAuCasque(m.commande);
  });
});

// --- UDP : messages du casque ---
const udp = dgram.createSocket({ type: 'udp4', reuseAddr: true });
udp.on('message', (buf, info) => {
  let m; try { m = JSON.parse(buf.toString()); } catch { return; }
  etat.casque = { adresse: info.address, vu: Date.now() };
  etat.dernierMessage = m;
  if (m.type === 'salle') etat.salle = m.salle;
  if (m.type === 'carnet' && !etat.carnet.includes(m.id)) etat.carnet.push(m.id);
  if (m.type === 'reset') etat.carnet = [];
  console.log(`[casque ${info.address}]`, JSON.stringify(m));
  diffuser({ type: 'casque', message: m, etat });
});
udp.bind(PORT_EVENTS, () => console.log(`Messages du casque : UDP ${PORT_EVENTS}`));

function envoyerAuCasque(commande) {
  if (!etat.casque) return console.log('Pas de casque connu, commande ignorée :', commande);
  const buf = Buffer.from(JSON.stringify(commande));
  udp.send(buf, PORT_CASQUE, etat.casque.adresse);
  console.log('[vers casque]', JSON.stringify(commande));
}

// --- Annonce : le casque apprend l'adresse du PC ---
const annonce = dgram.createSocket('udp4');
annonce.bind(() => {
  annonce.setBroadcast(true);
  setInterval(() => {
    const msg = Buffer.from(JSON.stringify({ type: 'regie', port: PORT_EVENTS }));
    for (const adr of adressesDiffusion()) annonce.send(msg, PORT_ANNONCE, adr);
  }, 2000);
});
function adressesDiffusion() {
  const out = new Set(['255.255.255.255', '127.0.0.1']);
  for (const liste of Object.values(os.networkInterfaces()))
    for (const i of liste || [])
      if (i.family === 'IPv4' && !i.internal) {
        const ip = i.address.split('.').map(Number), m = i.netmask.split('.').map(Number);
        out.add(ip.map((o, k) => (o & m[k]) | (~m[k] & 255)).join('.'));
      }
  return [...out];
}

serveur.listen(PORT_WEB, () => {
  console.log(`Régie : http://localhost:${PORT_WEB}`);
  console.log(`Projecteur 1 : http://localhost:${PORT_WEB}/projecteur.html?n=1`);
  console.log(`Projecteur 2 : http://localhost:${PORT_WEB}/projecteur.html?n=2`);
  for (const liste of Object.values(os.networkInterfaces()))
    for (const i of liste || []) if (i.family === 'IPv4' && !i.internal) console.log(`Adresse du PC sur le réseau : ${i.address}`);
});
