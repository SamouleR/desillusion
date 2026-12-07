// Connexion WebSocket à la régie, avec reconnexion automatique.
function connecter(surMessage, surEtat) {
  const ws = new WebSocket(`ws://${location.host}`);
  ws.onmessage = e => surMessage(JSON.parse(e.data));
  ws.onopen = () => surEtat && surEtat(true);
  ws.onclose = () => { surEtat && surEtat(false); setTimeout(() => connecter(surMessage, surEtat), 1500); };
  window.envoyer = m => ws.readyState === 1 && ws.send(JSON.stringify(m));
}
async function medias() { try { return await (await fetch('/medias.json')).json(); } catch { return {}; } }
