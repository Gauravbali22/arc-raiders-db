from PIL import Image, ImageDraw, ImageFont
S=1024
im=Image.new('RGB',(S,S),'#101c66'); d=ImageDraw.Draw(im)
for i in range(0,S,64):
    d.line([(i,0),(i,S)],fill='#1a2a8f',width=3); d.line([(0,i),(S,i)],fill='#1a2a8f',width=3)
# corner brackets
y='#ffd24a'; L=150; W=22; m=110
for (x0,y0,sx,sy) in [(m,m,1,1),(S-m,m,-1,1),(m,S-m,1,-1),(S-m,S-m,-1,-1)]:
    d.line([(x0,y0),(x0+sx*L,y0)],fill=y,width=W); d.line([(x0,y0),(x0,y0+sy*L)],fill=y,width=W)
f=ImageFont.truetype('bc700.ttf',400)
t='ARC'; b=d.textbbox((0,0),t,font=f); w=b[2]-b[0]
d.text(((S-w)/2-b[0],250-b[1]),t,font=f,fill=y)
f2=ImageFont.truetype('bc700.ttf',150)
t='RAIDERS DB'; b=d.textbbox((0,0),t,font=f2); w=b[2]-b[0]
d.text(((S-w)/2-b[0],690-b[1]),t,font=f2,fill='#ffffff')
im.save('icon.png')
