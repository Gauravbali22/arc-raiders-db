from PIL import Image, ImageDraw, ImageFont
S=1024
im=Image.new('RGB',(S,S),'#17111c'); d=ImageDraw.Draw(im)
cols=['#e5412d','#f28a1f','#f6c329','#4fb455','#22a3cc']
w=S//5
for i,c in enumerate(cols):
    d.rectangle([i*w,S-150,(i+1)*w if i<4 else S,S],fill=c)
y='#f6c329'; L=130; W=20; m=100
for (x0,y0,sx,sy) in [(m,m,1,1),(S-m,m,-1,1)]:
    d.line([(x0,y0),(x0+sx*L,y0)],fill=y,width=W); d.line([(x0,y0),(x0,y0+sy*L)],fill=y,width=W)
f=ImageFont.truetype('bc700.ttf',400); t='ARC'; b=d.textbbox((0,0),t,font=f)
d.text(((S-(b[2]-b[0]))/2-b[0],200-b[1]),t,font=f,fill='#e9e0cd')
f2=ImageFont.truetype('bc700.ttf',140); t='RAIDERS DB'; b=d.textbbox((0,0),t,font=f2)
d.text(((S-(b[2]-b[0]))/2-b[0],640-b[1]),t,font=f2,fill=y)
im.save('icon.png')
