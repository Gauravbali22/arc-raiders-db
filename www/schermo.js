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
      '<ol><li>Nel gioco, <b>fuori dal raid</b>, apri una di queste schermate: <b>Collezioni → Progetti</b>, <b>Officina</b> oppure <b>Gioca</b> (con le Missioni).</li>'+
      (t?'<li>Premi <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>P</kbd>. Senti un suono quando ha finito.</li>':'<li>La scorciatoia non è disponibile: usa «Leggi tra 5 secondi» e torna subito al gioco.</li>')+
      '<li>Torna qui: trovi i progetti segnati in «Ce l’ho».</li></ol>'+
      '<p><small>Usalo solo nei menu, mai durante il raid. Se la foto viene nera, metti il gioco in «Finestra senza bordi» nelle opzioni video.</small></p>'+
      (INFO&&INFO.tastoMappa&&window.ArcApp.mappaGioco?'<h4>🗺️ Cosa cercare, sopra il gioco</h4><p>In raid premi <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>M</kbd>: a lato dello schermo appare la mappa con i progetti e i materiali che ti mancano, e dove trovarli. <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>N</kbd> cambia mappa. Premi di nuovo <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>M</kbd> per nasconderla.</p><p><small>È una finestra separata sopra il gioco: non entra nel gioco e non fa foto. Serve il gioco in «Finestra senza bordi». Tieni aperta questa app (anche ridotta a icona).</small></p>':'')+
      '<div class="r"><button class="p" data-sc="tra5">Leggi tra 5 secondi</button>'+(ULT?'<button data-sc="ultimo">Ultima lettura</button>':'')+(INFO&&INFO.tastoMappa&&window.ArcApp.mappaGioco?'<button data-sc="mappa">Prova la mappa</button>':'')+'</div>');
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

// Officina: fila di caselle dei banchi in basso, livello in numeri romani nella striscia scura di ogni casella
function leggiOfficina(im){
  var W=im.width,H=im.height,k=Math.min(1,2560/W);var w=Math.round(W*k),h=Math.round(H*k);
  var c=document.createElement('canvas');c.width=w;c.height=h;var g=c.getContext('2d',{willReadFrequently:true});g.drawImage(im,0,0,w,h);
  var px=g.getImageData(0,0,w,h).data;
  function P(x,y){var i=(y*w+x)*4;return[px[i],px[i+1],px[i+2]]}
  function navy(p){return p[0]<34&&p[1]<38&&p[2]>=14&&p[2]<56&&p[2]-p[0]>7}
  function strip(p){return p[0]<15&&p[1]<18&&p[2]<34&&p[2]-p[0]>7}
  function chiaro(p){return Math.min(p[0],p[1],p[2])>130}
  var best=null;
  for(var y=Math.round(h*0.78);y<Math.round(h*0.95);y+=2){
    var segs=[],s=-1;
    for(var x=0;x<=w;x++){var ok=x<w&&navy(P(x,y));if(ok&&s<0)s=x;if(!ok&&s>=0){var L=x-s;if(L>h*0.045&&L<h*0.14)segs.push([s,x]);s=-1}}
    if(segs.length>=5&&(!best||segs.length>best.segs.length))best={y:y,segs:segs};
  }
  if(!best)return null;
  var maxL=Math.max.apply(null,best.segs.map(function(v){return v[1]-v[0]}));
  var good=best.segs.filter(function(v){return v[1]-v[0]>=maxL*0.9}).map(function(v){return v[0]});
  var pitch=1e9;for(var i=1;i<good.length;i++)pitch=Math.min(pitch,good[i]-good[i-1]);
  var cards=[];for(var i=0;i<good.length;i++){cards.push(good[i]);if(i+1<good.length){var nn=Math.round((good[i+1]-good[i])/pitch);for(var j=1;j<nn;j++)cards.push(Math.round(good[i]+(good[i+1]-good[i])*j/nn))}}
  best.segs=cards.map(function(a){return[a,a+maxL]});
  var out=[],Y=[];
  best.segs.forEach(function(sg){
    var L=sg[1]-sg[0],rows=[];
    for(var y=best.y;y<Math.min(h,best.y+h*0.09);y++){var n=0,t=0;for(var x=sg[0]+Math.round(L*0.25);x<sg[0]+Math.round(L*0.75);x+=2){t++;if(strip(P(x,y)))n++}if(n>=t*0.6)rows.push(y)}
    if(rows.length>=h*0.008)Y.push([rows[0],rows[rows.length-1]]);
  });
  if(Y.length<3)return out;
  var med=function(a){a=a.slice().sort(function(p,q){return p-q});return a[a.length>>1]};
  var y0=med(Y.map(function(v){return v[0]})),y1=med(Y.map(function(v){return v[1]}));
  best.segs.forEach(function(sg){
    var L=sg[1]-sg[0],bg=0,cnt=0;
    for(var yy=y0;yy<=y1;yy++){if(strip(P(sg[0]+Math.round(L*0.5),yy)))cnt++}
    if(cnt<(y1-y0+1)*0.6)return;
    var runs=[],r=-1;
    for(var x=sg[0]+Math.round(L*0.55);x<=sg[1];x++){var n=0;if(x<sg[1])for(var yy=y0;yy<=y1;yy++)if(Math.min.apply(null,P(x,yy))>50)n++;var on=n>=(y1-y0+1)*0.3;if(on&&r<0)r=x;if(!on&&r>=0){runs.push(x-r);r=-1}}
    if(!runs.length)return;
    var sw=Math.min.apply(null,runs),s='';runs.forEach(function(q){s+=q>sw*2.2?'V':'I'});
    var v={I:1,II:2,III:3,IV:4,V:5}[s];if(v)out.push({x:sg[0]/w,lv:v,s:s});
  });
  return out;
}

  var ORD_BANCHI=['workbench','explosives_bench','equipment_bench','utility_bench','weapon_bench','refiner','med_station','research_station'];
  function norm(t){return String(t||'').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/[^a-z0-9]+/g,'')}
  function lev(a,b){if(Math.abs(a.length-b.length)>3)return 99;var d=[];for(var i=0;i<=a.length;i++){d[i]=[i]}for(var j=1;j<=b.length;j++)d[0][j]=j;for(i=1;i<=a.length;i++)for(j=1;j<=b.length;j++)d[i][j]=Math.min(d[i-1][j]+1,d[i][j-1]+1,d[i-1][j-1]+(a[i-1]===b[j-1]?0:1));return d[a.length][b.length]}
  function missioniDalTesto(testo){
    if(!window.arcMissioni)return null;
    var tutto=(testo||[]).map(function(l){return l.t}).join('\n');
    if(!/MISSION/i.test(tutto))return null;
    var Q=window.arcMissioni(),byId={};Q.forEach(function(q){byId[q.id]=q;q.k=norm(q.n)});
    var attive=[];
    (testo||[]).forEach(function(l){var k=norm(l.t);if(k.length<5)return;var bq=null,bd=99;Q.forEach(function(q){var dd=lev(k,q.k);if(dd<bd){bd=dd;bq=q}});if(bq&&bd<=Math.max(1,Math.floor(bq.k.length*0.15))&&attive.indexOf(bq)<0)attive.push(bq)});
    if(!attive.length)return null;
    var fatte={};function su(q){(q.prev||[]).forEach(function(id){if(!fatte[id]&&byId[id]){fatte[id]=1;su(byId[id])}})}
    attive.forEach(su);attive.forEach(function(q){delete fatte[q.id]});
    return {attive:attive.map(function(q){return q.n}),fatte:Object.keys(fatte)};
  }
  function analizza(r){
    ULT=r;
    if(r.errore){window.ArcApp.suono('no');toast('Non riesco a fare la foto: '+r.errore);return}
    if(r.nero){window.ArcApp.suono('no');toast('La foto è nera: metti il gioco in «Finestra senza bordi».');mostraUltimo();return}
    var tx=trovatoDalTesto(r.testo);
    var im=new Image();
    im.onload=function(){
      var off=null;try{off=leggiOfficina(im)}catch(e){}
      if(off&&off.length===ORD_BANCHI.length){
        var m={};off.forEach(function(o,i){m[ORD_BANCHI[i]]=o.lv});
        var n=window.arcSegnaBanchi?window.arcSegnaBanchi(m):0;
        r.esito={tipo:'officina',banchi:m,cambiati:n};
        window.ArcApp.suono('ok');toast('Officina letta: '+off.length+' banchi. Livelli aggiornati: '+n+'.');
        return mostraUltimo();
      }
      var mi=missioniDalTesto(r.testo);
      if(mi){
        var nm=window.arcSegnaMissioni?window.arcSegnaMissioni(mi.fatte):0;
        r.esito={tipo:'missioni',attive:mi.attive,nuove:nm};
        window.ArcApp.suono('ok');toast('Missioni lette: '+mi.attive.length+' in corso. Completate segnate: '+nm+'.');
        return mostraUltimo();
      }
      var res=[];try{res=unici(window.analyzeShot(im))}catch(e){res=[]}
      var sicuri=res.filter(function(x){return !x.dubbio&&x.sel!=='-'}).map(function(x){return x.sel});
      INCERTI=res.filter(function(x){return x.dubbio&&x.sel!=='-'&&!(window.arcHoProgetto&&window.arcHoProgetto(x.sel))});
      var nuovi=window.arcSegnaProgetti?window.arcSegnaProgetti(sicuri):0;
      r.esito={tipo:'progetti',visti:res.length,nuovi:nuovi,sicuri:sicuri.length,progetti:tx.progetti,n:tx.n,tot:tx.tot};
      if(!res.length&&!tx.progetti){r.esito.tipo='niente';window.ArcApp.suono('no');toast('Non riconosco questa schermata. Va bene: Collezioni → Progetti, Officina, oppure Gioca con le Missioni.')}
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
    else if(e.tipo==='officina'){
      var B={};(window.arcBanchi?window.arcBanchi():[]).forEach(function(b){B[b.id]=b.n});
      h+='<p>Officina: <span class="ok">livelli aggiornati <b>'+(e.cambiati||0)+'</b></span>.</p><p>'+Object.keys(e.banchi).map(function(k){return esc(B[k]||k)+': <b>'+e.banchi[k]+'</b>'}).join('<br>')+'</p><p><small>Se un nome non corrisponde al banco giusto, dimmelo.</small></p>';
    }
    else if(e.tipo==='missioni'){
      h+='<p>Missioni in corso: <b>'+esc(e.attive.join(', '))+'</b>.</p><p class="ok">Quelle prima di queste nella catena sono fatte: nuove segnate <b>'+(e.nuove||0)+'</b>.</p><p><small>Il gioco ne mostra solo alcune: apri anche le missioni di ogni mercante e rileggi.</small></p>';
    }
    else if(e.tipo==='niente'){
      h+='<p class="ko">Non riconosco questa schermata.</p><p>Funziona con: <b>Collezioni → Progetti</b>, <b>Officina</b> (i banchi in basso) e <b>Gioca</b> (riquadro Missioni).</p>';
    }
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
    else if(a==='mappa'){window.ArcApp.mappaGioco()}
    else if(a==='tra5'){toast('Torna al gioco: foto tra 5 secondi…');window.ArcApp.cattura(5)}
  });

  window.ArcApp.info().then(function(s){
    try{INFO=typeof s==='string'?JSON.parse(s):s}catch(e){INFO={}}
    if(!INFO||!INFO.schermo)return;
    var bt=document.createElement('button');bt.id='arc-sc-btn';bt.textContent='📸 Leggi dal gioco';
    bt.title=INFO.tasto?'Scorciatoia: '+INFO.tasto:'';document.body.appendChild(bt);
  });
})();
