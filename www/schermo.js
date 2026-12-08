/* Lettura dal gioco (solo app Windows 1.2+). L'app fa una foto dello schermo quando premi Ctrl+Alt+P
   (o il tasto qui sotto) e la riconosce qui. Non legge la memoria né i file del gioco. Sul sito non fa nulla. */
(function(){
  if(!window.ArcApp||!window.ArcApp.cattura) return;
  var INFO=null, ULT=null, INCERTI=[];
  var css=document.createElement('style');
  css.textContent=
  '#arc-sc-btn{position:fixed;right:10px;bottom:44px;z-index:9998;font:600 12px Inter,system-ui,sans-serif;background:#ffd24a;color:#101c66;border:0;border-radius:999px;padding:8px 13px;cursor:pointer;box-shadow:0 4px 14px rgba(0,0,0,.25)}'+
  '#arc-sc{position:fixed;right:12px;bottom:90px;z-index:9999;width:min(460px,calc(100% - 24px));max-height:calc(100vh - 120px);overflow:auto;background:#101c66;color:#fff;border:2px solid #ffd24a;border-radius:14px;box-shadow:0 12px 40px rgba(0,0,0,.45);padding:14px 16px;font:14px/1.45 Inter,system-ui,sans-serif}'+
  '#arc-sc h4{margin:0 0 6px;font:700 20px "Barlow Condensed",sans-serif;letter-spacing:.04em;text-transform:uppercase;color:#ffd24a}'+
  '#arc-sc p{margin:6px 0}#arc-sc ol{margin:6px 0;padding-left:20px}#arc-sc kbd{background:#fff;color:#101c66;border-radius:5px;padding:1px 6px;font:700 12px Inter,sans-serif}'+
  '#arc-sc .r{display:flex;gap:8px;flex-wrap:wrap;margin-top:10px}#arc-sc button{font:600 13px Inter,system-ui,sans-serif;border-radius:10px;padding:8px 13px;cursor:pointer;border:1px solid rgba(255,255,255,.35);background:transparent;color:#fff}#arc-sc button.p{background:#ffd24a;color:#101c66;border-color:#ffd24a}'+
  '#arc-sc .x{float:right;border:0!important;padding:2px 6px!important;font-size:18px!important}'+
  '#arc-sc .inc{display:grid;gap:8px;margin-top:8px}#arc-sc .inc>div{display:flex;gap:10px;align-items:center;background:rgba(255,255,255,.08);border-radius:10px;padding:6px}#arc-sc .inc img{width:56px;height:56px;border-radius:8px;flex:none}#arc-sc .inc .o{display:flex;flex-wrap:wrap;gap:5px}#arc-sc .inc button{padding:4px 8px;font-size:12px}'+
  '#arc-sc .ok{color:#8ff0b0}#arc-sc .ko{color:#ffb3ae}#arc-sc small{opacity:.8}'+
  '#arc-sc-toast{position:fixed;left:50%;top:14px;transform:translateX(-50%);z-index:10000;background:#101c66;color:#fff;border:2px solid #ffd24a;border-radius:12px;padding:10px 16px;font:600 14px Inter,system-ui,sans-serif;box-shadow:0 10px 30px rgba(0,0,0,.4)}';
  document.head.appendChild(css);
  function esc(s){return String(s==null?'':s).replace(/[&<>"]/g,function(c){return{'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]})}
  function nome(k){try{return window.arcNomeProgetto?window.arcNomeProgetto(k):k}catch(e){return k}}
  function toast(t){var el=document.getElementById('arc-sc-toast');if(!el){el=document.createElement('div');el.id='arc-sc-toast';document.body.appendChild(el)}el.textContent=t;clearTimeout(toast.t);toast.t=setTimeout(function(){el.remove()},6000)}
  function pannello(html){var el=document.getElementById('arc-sc');if(!el){el=document.createElement('div');el.id='arc-sc';document.body.appendChild(el)}el.innerHTML='<button class="x" data-sc="chiudi" title="Chiudi">✕</button>'+html}
  function chiudi(){var el=document.getElementById('arc-sc');if(el)el.remove()}

  function guida(){
    var t=INFO&&INFO.tasto;
    pannello('<h4>📸 Leggi dal gioco</h4>'+
      '<p>L’app fa una foto dello schermo e segna da sola i progetti che hai. Non tocca il gioco: è come uno screenshot.</p>'+
      '<ol><li>Nel gioco, <b>fuori dal raid</b>, apri <b>Collezioni → Progetti</b>.</li>'+
      (t?'<li>Premi <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>P</kbd>. Senti un suono quando ha finito.</li>':'<li>La scorciatoia non è disponibile: usa «Leggi tra 5 secondi» e torna subito al gioco.</li>')+
      '<li>Torna qui: trovi i progetti segnati in «Ce l’ho».</li></ol>'+
      '<p><small>Usalo solo nei menu, mai durante il raid. Se la foto viene nera, metti il gioco in «Finestra senza bordi» nelle opzioni video.</small></p>'+
      '<div class="r"><button class="p" data-sc="tra5">Leggi tra 5 secondi</button>'+(ULT?'<button data-sc="ultimo">Ultima lettura</button>':'')+'</div>');
  }

  // risolve i doppioni: ogni progetto compare una sola volta
  function unici(res){
    var usati={},ord=res.slice().sort(function(a,b){return b.s-a.s});
    ord.forEach(function(r){
      if(!usati[r.sel]){usati[r.sel]=1;r.dubbio=r.s<0.7;return}
      var alt=(r.opt||[]).filter(function(k){return !usati[k]});
      r.dubbio=true;r.sel=alt.length?alt[0]:'-';if(alt.length)usati[alt[0]]=1;
    });
    return res;
  }

  function trovatoDalTesto(testo){
    var tutto=(testo||[]).map(function(l){return l.t}).join('\n');
    var m=tutto.match(/TROVAT\w*\s*[:.]?\s*(\d{1,3})\s*\/\s*(\d{2,3})/i);
    return {progetti:/PROGETTI/i.test(tutto)&&/COLLEZION/i.test(tutto)||!!m, n:m?+m[1]:null, tot:m?+m[2]:null, tutto:tutto};
  }

  function analizza(r){
    ULT=r;
    if(r.errore){window.ArcApp.suono('no');toast('Non riesco a fare la foto: '+r.errore);return}
    if(r.nero){window.ArcApp.suono('no');toast('La foto è nera: metti il gioco in «Finestra senza bordi».');mostraUltimo();return}
    var tx=trovatoDalTesto(r.testo);
    var im=new Image();
    im.onload=function(){
      var res=[];try{res=unici(window.analyzeShot(im))}catch(e){res=[]}
      var sicuri=res.filter(function(x){return !x.dubbio&&x.sel!=='-'}).map(function(x){return x.sel});
      INCERTI=res.filter(function(x){return x.dubbio&&x.sel!=='-'&&!(window.arcHoProgetto&&window.arcHoProgetto(x.sel))});
      var nuovi=window.arcSegnaProgetti?window.arcSegnaProgetti(sicuri):0;
      r.esito={visti:res.length,nuovi:nuovi,sicuri:sicuri.length,progetti:tx.progetti,n:tx.n,tot:tx.tot};
      if(!res.length&&!tx.progetti){window.ArcApp.suono('no');toast('Non vedo la schermata Progetti. Apri Collezioni → Progetti e riprova.')}
      else{window.ArcApp.suono('ok');toast('Progetti letti: '+res.length+(tx.n!=null?' su '+tx.n+' trovati nel gioco':'')+'. Nuovi segnati: '+nuovi+(INCERTI.length?'. Da controllare: '+INCERTI.length:''))}
      mostraUltimo();
    };
    im.onerror=function(){window.ArcApp.suono('no');toast('Non riesco a leggere la foto.')};
    im.src=r.img;
  }

  function mostraUltimo(){
    var r=ULT;if(!r)return guida();
    var e=r.esito||{};
    var h='<h4>📸 Ultima lettura</h4>';
    if(r.nero)h+='<p class="ko">La foto è venuta nera. Nelle opzioni video del gioco scegli «Finestra senza bordi» e riprova.</p>';
    else{
      h+='<p>Progetti riconosciuti: <b>'+(e.visti||0)+'</b>'+(e.n!=null?' (il gioco dice <b>'+e.n+'/'+e.tot+'</b>)':'')+'. <span class="ok">Nuovi segnati: <b>'+(e.nuovi||0)+'</b></span>.</p>';
      if(e.n!=null&&e.visti<e.n)h+='<p class="ko">Me ne sono sfuggiti '+(e.n-e.visti)+'. Prova a ingrandire la finestra del gioco o a rifare la foto.</p>';
      if(INCERTI.length){
        h+='<p>Questi non sono sicuro: tocca il nome giusto.</p><div class="inc">'+INCERTI.map(function(x,i){
          var opt=[x.sel].concat((x.opt||[]).filter(function(k){return k!==x.sel})).slice(0,4);
          return '<div><img src="'+x.img+'" alt=""><div class="o">'+opt.map(function(k){return '<button data-sc-ok="'+i+'" data-k="'+esc(k)+'">'+esc(nome(k))+'</button>'}).join('')+'<button data-sc-ok="'+i+'" data-k="-">Nessuno</button></div></div>'}).join('')+'</div>';
      }
    }
    if(r.processo)h+='<p><small>Finestra fotografata: '+esc(r.finestra||r.processo)+(r.lingua?' · testo: '+esc(r.lingua):'')+'</small></p>';
    h+='<div class="r"><button class="p" data-sc="tra5">Rileggi tra 5 secondi</button><button data-sc="guida">Come si usa</button></div>';
    pannello(h);
  }
  window.__arcShot=analizza;

  document.addEventListener('click',function(ev){
    var b=ev.target.closest('[data-sc],[data-sc-ok],#arc-sc-btn');if(!b)return;
    if(b.id==='arc-sc-btn'){if(document.getElementById('arc-sc'))chiudi();else if(ULT)mostraUltimo();else guida();return}
    if(b.dataset.scOk!=null){var x=INCERTI[+b.dataset.scOk],k=b.dataset.k;if(x&&k!=='-'&&window.arcSegnaProgetti)window.arcSegnaProgetti([k]);INCERTI.splice(+b.dataset.scOk,1);mostraUltimo();return}
    var a=b.dataset.sc;
    if(a==='chiudi')chiudi();
    else if(a==='guida')guida();
    else if(a==='ultimo')mostraUltimo();
    else if(a==='tra5'){toast('Torna al gioco: foto tra 5 secondi…');window.ArcApp.cattura(5)}
  });

  window.ArcApp.info().then(function(s){
    try{INFO=typeof s==='string'?JSON.parse(s):s}catch(e){INFO={}}
    if(!INFO||!INFO.schermo)return;
    var bt=document.createElement('button');bt.id='arc-sc-btn';bt.textContent='📸 Leggi dal gioco';
    bt.title=INFO.tasto?'Scorciatoia: '+INFO.tasto:'';document.body.appendChild(bt);
  });
})();
