// Scarica gli orari ufficiali delle condizioni delle mappe da arcraiders.com e li salva in eventi.json.
// Il formato della pagina (array "liveEntries") e' lo stesso letto da maleoipTu/arc-raiders-event-tracker (MIT).
import { writeFileSync, readFileSync, existsSync } from 'node:fs';
function extract(html, key) {
  for (const token of [`\\"${key}\\":`, `"${key}":`]) {
    const at = html.indexOf(token);
    if (at < 0) continue;
    const start = html.indexOf('[', at + token.length);
    let depth = 0, inStr = false;
    const esc = token.startsWith('\\');
    const src = esc ? html.slice(start).replaceAll('\\"', '"') : html.slice(start);
    for (let i = 0; i < src.length; i++) {
      const ch = src[i];
      if (ch === '"' && src[i - 1] !== '\\') inStr = !inStr;
      if (inStr) continue;
      if (ch === '[') depth++;
      if (ch === ']' && --depth === 0) return JSON.parse(src.slice(0, i + 1));
    }
  }
  return [];
}
const res = await fetch('https://arcraiders.com/map-conditions', { headers: { 'User-Agent': 'Mozilla/5.0 (arc-raiders-db orari eventi)' } });
if (!res.ok) throw new Error('HTTP ' + res.status);
const entries = extract(await res.text(), 'liveEntries');
if (!entries.length) throw new Error('Nessun orario trovato nella pagina');
const events = entries.map(e => ({ conditionName: e.conditionName, mapDisplayName: e.mapDisplayName, startTimestamp: e.startTimestamp, endTimestamp: e.endTimestamp }))
  .filter(e => e.conditionName && e.startTimestamp && e.endTimestamp > e.startTimestamp);
const old = existsSync('eventi.json') ? readFileSync('eventi.json', 'utf8') : '';
const same = old && JSON.stringify(JSON.parse(old).events) === JSON.stringify(events);
if (!same) writeFileSync('eventi.json', JSON.stringify({ syncedAt: Date.now(), source: 'https://arcraiders.com/map-conditions', events }, null, 1));
console.log(events.length, 'eventi', same ? '(invariati)' : '(aggiornati)');
