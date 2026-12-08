import re,json,os,sys,shutil
# uso (dal clone /home/user/arc-raiders-db): python3 scripts/pubblica.py "nota" file1 file2 ...   (file da /mnt/project-files/sito-arc-raiders/)
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); S='/mnt/project-files/sito-arc-raiders'
nota=sys.argv[1]
for f in sys.argv[2:]: shutil.copy(os.path.join(S,f),os.path.join(R,'www',f))
p=R+'/www/index.html'; s=open(p).read()
s=re.sub(r'<link rel="preconnect" href="https://fonts.googleapis.com">\s*<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>\s*<link href="https://fonts.googleapis.com/css2[^"]*" rel="stylesheet">','<link href="fonts/fonts.css" rel="stylesheet">',s)
assert 'fonts.googleapis' not in s
if 'aggiorna.js' not in s: s=s.replace('</body>','<script src="aggiorna.js"></script>\n</body>',1)
assert s.count('aggiorna.js')==1
# «Leggi dal gioco» (solo app Windows): script schermo.js + agganci dentro lo script principale
if 'schermo.js' not in s: s=s.replace('<script src="aggiorna.js"></script>','<script src="aggiorna.js"></script><script src="schermo.js"></script>',1)
assert s.count('schermo.js')==1
A='window.analyzeShot=analyzeShot;window.SHOT=SHOT;'
if 'arcSegnaProgetti' not in s:
    assert s.count(A)==1
    s=s.replace(A,A+'window.arcSegnaProgetti=function(ids){own=own||{};let n=0;(ids||[]).forEach(id=>{if(D.bps.find(b=>b.id===id)&&!own[id]){own[id]=1;n++}});if(n){saveOwn();try{renderTabs();renderFilters();renderList()}catch(e){}}return n};window.arcHoProgetto=id=>!!(own&&own[id]);window.arcNomeProgetto=k=>bpName(k);window.arcImgProgetto=k=>bpImg(k);window.arcNumProgetti=()=>D.bps.length;'+"window.arcSegnaBanchi=function(m){let n=0;Object.keys(m||{}).forEach(id=>{if(D.benches.find(b=>b.id===id)&&TL.bench[id]!==m[id]){TL.bench[id]=m[id];n++}});if(n){save('bench');try{renderTabs();renderList()}catch(e){}}return n};window.arcBanchi=()=>D.benches.map(b=>({id:b.id,n:b.n,lv:TL.bench[b.id]||0}));window.arcMissioni=()=>D.quests.map(q=>({id:q.id,n:q.n,prev:q.prev||[],done:!!doneQ[q.id]}));window.arcSegnaMissioni=function(ids){let n=0;(ids||[]).forEach(id=>{if(D.quests.find(q=>q.id===id)&&!doneQ[id]){doneQ[id]=1;n++}});if(n){saveQ();try{renderTabs();renderList()}catch(e){}}return n};")
open(p,'w').write(s)
W=R+'/www'
files=sorted(os.path.relpath(os.path.join(d,f),W) for d,_,fs in os.walk(W) for f in fs if f!='versione.json')
v=json.load(open(R+'/version.json')); v['contenuti']+=1; v['file']=files; v['note']=nota
json.dump(v,open(R+'/version.json','w'),ensure_ascii=False,indent=1)
open(W+'/versione.json','w').write('{"contenuti":%d}\n'%v['contenuti'])
print('contenuti',v['contenuti'])
