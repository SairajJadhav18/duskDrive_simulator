from PIL import Image
sh=Image.open('hero_sheet_recolor.png').convert('RGBA')
def fr(c,r): return sh.crop((c*64,r*128,c*64+64,r*128+128))
stand=fr(1,0); arms=fr(1,3)
CW,CH=96,80; GROUND=76
b=stand.crop((17,32,47,96)).rotate(90,expand=True)      # 64x30, head left, body bottom row ~26
# bring the raised rear leg down onto the sand: columns >=34, rows <15 move down 7
legsrc=b.crop((34,0,64,30))
up=legsrc.crop((0,0,30,15)); lo=legsrc.crop((0,15,30,30))
newlegs=Image.new('RGBA',(30,30),(0,0,0,0))
newlegs.alpha_composite(up,(0,7)); newlegs.alpha_composite(lo,(0,15))
b2=b.copy(); b2.paste((0,0,0,0),(34,0,64,30)); b2.alpha_composite(newlegs,(34,0))
def put(img,xy,y_body_bottom=26):
    c=Image.new('RGBA',(CW,CH),(0,0,0,0)); c.alpha_composite(img,xy); return c
lie=put(b2,(14,GROUND-26))
HX=50
legs=lie.crop((HX,0,CW,CH))
def sit(upim,ytop):
    c=Image.new('RGBA',(CW,CH),(0,0,0,0)); c.alpha_composite(legs,(HX,0))
    c.alpha_composite(upim,(HX-upim.width//2+4,ytop+4)); return c
u1=stand.crop((17,32,47,66))
u2=arms.crop((19,38,50,78))
# bend the raised arm: top rows lean forward in steps
a=u2.copy(); px=a.load()
w,h=a.size
rows=list(range(0,14))
for y in rows:
    dx=int(round((14-y)*0.45))
    line=[px[x,y] for x in range(w)]
    for x in range(w): px[x,y]=(0,0,0,0)
    for x in range(w):
        if line[x][3]>0 and x+dx<w: px[x+dx,y]=line[x]
u2=a.crop((0,0,w,h-6))
def bend(img,k):
    a=img.copy(); px=a.load(); w,h=a.size
    for y in range(0,14):
        dx=int(round((14-y)*k))
        line=[px[x,y] for x in range(w)]
        for x in range(w): px[x,y]=(0,0,0,0)
        for x in range(w):
            if line[x][3]>0 and x+dx<w: px[x+dx,y]=line[x]
    return a
def cheer(frame,k):
    up=bend(frame.crop((19,38,50,76)),k); legs=stand.crop((17,66,47,96))
    c=Image.new('RGBA',(CW,CH),(0,0,0,0))
    c.alpha_composite(legs,(33,GROUND-30)); c.alpha_composite(up,(34,GROUND-30-up.height)); return c
cells=[lie, sit(u1,GROUND-14-u1.height+2), sit(u2,GROUND-14-u2.height+2), cheer(arms,0.45), cheer(fr(0,3),0.2)]
sheet=Image.new('RGBA',(CW*5,CH),(0,0,0,0))
for i,c in enumerate(cells): sheet.paste(c,(i*CW,0))
sheet.save('pose.png')
bg=Image.new('RGBA',sheet.size,(110,70,90,255))
for i in range(5):
    for x in range(i*CW,i*CW+CW): bg.putpixel((x,GROUND),(40,30,30,255))
bg.alpha_composite(sheet); bg.resize((sheet.width*4,sheet.height*4),Image.NEAREST).save('pose_view.png')
