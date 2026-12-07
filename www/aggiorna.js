/* Aggiornamenti automatici dell'app (solo dentro l'app Windows/Android: sul sito non fa nulla) */
(function(){
  var REPO='Gauravbali22/arc-raiders-db';
  var RAW='https://raw.githubusercontent.com/'+REPO+'/main/';
  if(!window.ArcApp) return;
  var css=document.createElement('style');
  css.textContent='#arc-upd{position:fixed;left:50%;transform:translateX(-50%);top:12px;z-index:9999;width:min(560px,calc(100% - 20px));background:#101c66;color:#fff;border:2px solid #ffd24a;border-radius:14px;box-shadow:0 12px 40px rgba(0,0,0,.45);padding:14px 16px;font-family:Inter,system-ui,sans-serif;font-size:14px;line-height:1.4}'+
  '#arc-upd b{display:block;font-family:"Barlow Condensed",sans-serif;font-size:20px;letter-spacing:.04em;text-transform:uppercase;color:#ffd24a;margin-bottom:2px}'+
  '#arc-upd .n{opacity:.9;margin:2px 0 10px;white-space:pre-line;max-height:30vh;overflow:auto}#arc-upd .r{display:flex;gap:8px;flex-wrap:wrap;align-items:center}'+
  '#arc-upd button{font:600 14px Inter,system-ui,sans-serif;border-radius:10px;padding:9px 16px;cursor:pointer;border:1px solid rgba(255,255,255,.35);background:transparent;color:#fff}'+
  '#arc-upd button.p{background:#ffd24a;color:#101c66;border-color:#ffd24a}#arc-upd .bar{height:6px;background:rgba(255,255,255,.2);border-radius:4px;overflow:hidden;margin-top:10px}#arc-upd .bar i{display:block;height:100%;width:0;background:#ffd24a;transition:width .2s}';
  document.head.appendChild(css);
  var box=null, saltata=false, busy=false;
  function esc(s){return String(s||'').replace(/[&<>]/g,function(c){return{'&':'&amp;','<':'&lt;','>':'&gt;'}[c]})}
  function show(title,note,btns){
    if(!box){box=document.createElement('div');box.id='arc-upd';document.body.appendChild(box)}
    box.innerHTML='<b>'+esc(title)+'</b><div class="n">'+esc(note)+'</div><div class="r"></div>';
    var r=box.querySelector('.r');
    btns.forEach(function(b){var e=document.createElement('button');e.textContent=b[0];if(b[2])e.className='p';e.onclick=b[1];r.appendChild(e)});
  }
  function hide(){if(box){box.remove();box=null}}
  window.__arcUpd=function(m){
    if(typeof m==='string')try{m=JSON.parse(m)}catch(e){return}
    if(!box)return;
    if(m.stato==='progress'){var i=box.querySelector('.bar i');if(i)i.style.width=Math.round(100*m.fatto/Math.max(1,m.totale))+'%'}
    else if(m.stato==='ok'){show('Aggiornata!','Riavvio in corso…',[]);setTimeout(function(){location.reload()},700)}
    else if(m.stato==='errore'){busy=false;show('Aggiornamento non riuscito','Controlla la connessione e riprova. ('+esc(m.msg)+')',[['Riprova',function(){controlla(true)},true],['Chiudi',hide]])}
  };
  async function controlla(forza){
    if(busy||(saltata&&!forza))return;
    var info;try{info=JSON.parse(await window.ArcApp.info())}catch(e){return}
    var v;try{var r=await fetch(RAW+'version.json?t='+Date.now(),{cache:'no-store'});if(!r.ok)return;v=await r.json()}catch(e){return}
    var link=info.os==='android'?v.apk:v.exe;
    if(v.app>info.app&&link){
      show('Nuova versione dell’app',(v.note_app||v.note||'')+'\nScarica e installa il nuovo file: i tuoi progressi restano.',[['Scarica',function(){window.ArcApp.apri(link)},true],['Più tardi',function(){saltata=true;hide()}]]);
      return;
    }
    if(v.contenuti>info.contenuti&&Array.isArray(v.file)){
      show('Aggiornamento disponibile',v.note||'Dati e correzioni nuove.',[['Aggiorna',function(){
        busy=true;show('Aggiornamento in corso…','Non chiudere l’app.',[]);
        box.insertAdjacentHTML('beforeend','<div class="bar"><i></i></div>');
        window.ArcApp.update(RAW+'www/',JSON.stringify(v.file),String(v.contenuti));
      },true],['Più tardi',function(){saltata=true;hide()}]]);
    }
  }
  setTimeout(controlla,2500);
  setInterval(controlla,6*3600*1000);
  document.addEventListener('visibilitychange',function(){if(!document.hidden)controlla()});
})();
