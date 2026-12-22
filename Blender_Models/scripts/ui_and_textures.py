# Melha 2.0 - UI sprites, textures and skies
import cairocffi as cairo, numpy as np, cv2, math, os
O='/home/claude/unity/Melha/'
os.makedirs(O+'UI',exist_ok=True)
rng=np.random.default_rng(7)

def surf(w,h):
    s=cairo.ImageSurface(cairo.FORMAT_ARGB32,w,h); return s,cairo.Context(s)
def save(s,n): s.write_to_png(O+'UI/'+n+'.png')
def rrect(c,x,y,w,h,r):
    c.new_sub_path(); c.arc(x+w-r,y+r,r,-math.pi/2,0); c.arc(x+w-r,y+h-r,r,0,math.pi/2)
    c.arc(x+r,y+h-r,r,math.pi/2,math.pi); c.arc(x+r,y+r,r,math.pi,1.5*math.pi); c.close_path()
def lin(y0,y1,a,b):
    g=cairo.LinearGradient(0,y0,0,y1); g.add_color_stop_rgba(0,*a); g.add_color_stop_rgba(1,*b); return g

# chunky "mobile" button, white so Unity can tint it; 9-slice border 48
s,c=surf(192,160)
rrect(c,4,14,184,142,46); c.set_source_rgba(.55,.55,.55,1); c.fill()          # bottom lip (tints darker)
rrect(c,4,4,184,138,46); c.set_source(lin(4,142,(1,1,1,1),(.86,.86,.86,1))); c.fill()
rrect(c,16,12,160,46,23); c.set_source(lin(12,58,(1,1,1,.9),(1,1,1,0))); c.fill()
save(s,'ui_button')
s,c=surf(160,160); rrect(c,4,4,152,152,44); c.set_source_rgba(1,1,1,1); c.fill(); save(s,'ui_panel')
s,c=surf(96,96); c.arc(48,48,46,0,2*math.pi); c.set_source_rgba(1,1,1,1); c.fill(); save(s,'ui_circle')

def star(c,cx,cy,R,r=.5):
    for i in range(10):
        a=-math.pi/2+i*math.pi/5; q=R if i%2==0 else R*r
        (c.move_to if i==0 else c.line_to)(cx+q*math.cos(a),cy+q*math.sin(a))
    c.close_path()
c0=None
for n,top,bot,ed in (('ui_star',(1,.93,.42,1),(1,.68,.08,1),(.85,.45,.02,1)),('ui_star_off',(.36,.4,.5,.9),(.25,.29,.38,.9),(.16,.19,.27,.9))):
    s,c=surf(256,256); c.set_line_join(cairo.LINE_JOIN_ROUND)
    star(c,128,138,98,.56); c.set_source_rgba(*ed); c.set_line_width(38); c.stroke_preserve(); c.fill()
    star(c,128,134,94,.56); c.set_source(lin(30,220,top,bot)); c.set_line_width(20); c.stroke_preserve(); c.fill()
    save(s,n)

def icon(name,draw):
    s,c=surf(128,128); c.set_source_rgba(1,1,1,1); c.set_line_width(16)
    c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND); draw(c); save(s,name)
def play(c): c.move_to(44,30); c.line_to(100,64); c.line_to(44,98); c.close_path(); c.stroke_preserve(); c.fill()
def pause(c):
    for x in (44,84): c.move_to(x,34); c.line_to(x,94)
    c.set_line_width(20); c.stroke()
def home(c):
    c.move_to(20,64); c.line_to(64,26); c.line_to(108,64); c.stroke(); rrect(c,34,58,60,48,8); c.fill()
def retry(c):
    c.arc(64,66,36,-.9,4.4); c.stroke(); c.move_to(70,14); c.line_to(98,36); c.line_to(66,50); c.close_path(); c.set_line_width(8); c.stroke_preserve(); c.fill()
def lock(c):
    c.arc(64,50,24,math.pi,0); c.set_line_width(14); c.stroke(); rrect(c,28,54,72,54,12); c.fill()
def grid(c):
    for x in (26,70):
        for y in (26,70): rrect(c,x,y,34,34,9); c.fill()
def snd(c):
    c.move_to(22,50); c.line_to(42,50); c.line_to(66,28); c.line_to(66,100); c.line_to(42,78); c.line_to(22,78); c.close_path(); c.set_line_width(6); c.stroke_preserve(); c.fill()
    c.set_line_width(11); c.arc(66,64,20,-.8,.8); c.stroke(); c.arc(66,64,40,-.8,.8); c.stroke()
def note(c):
    c.set_line_width(12); c.move_to(48,92); c.line_to(48,32); c.line_to(98,22); c.line_to(98,82); c.stroke()
    for x,y in ((36,94),(86,84)): c.arc(x,y,15,0,6.3); c.fill()
def cross(c): c.move_to(34,34); c.line_to(94,94); c.move_to(94,34); c.line_to(34,94); c.stroke()
def clock(c): c.set_line_width(13); c.arc(64,66,42,0,6.3); c.stroke(); c.move_to(64,42); c.line_to(64,68); c.line_to(80,78); c.stroke()
for n,f in dict(play=play,pause=pause,home=home,retry=retry,lock=lock,levels=grid,sound=snd,music=note,close=cross,clock=clock).items(): icon('ic_'+n,f)
# sugar cube + salt cube icons (coloured)
def cube(n,top,l,r):
    s,c=surf(128,128); c.set_line_join(cairo.LINE_JOIN_ROUND); c.set_line_width(8)
    for pts,col in (([(64,16),(108,38),(64,62),(20,38)],top),([(20,38),(64,62),(64,114),(20,90)],l),([(108,38),(64,62),(64,114),(108,90)],r)):
        for i,p in enumerate(pts): (c.move_to if i==0 else c.line_to)(*p)
        c.close_path(); c.set_source_rgba(*col,1); c.stroke_preserve(); c.fill()
    save(s,n)
cube('ic_sugar',(1,.93,.62),(1,.78,.3),(.93,.62,.16)); cube('ic_salt',(1,1,1),(.84,.92,1),(.66,.8,.95))

# ---------- textures (tileable)
T=O+'Textures/'
N=1024
def tnoise(n,octs,seed,pw=.55):
    r=np.random.default_rng(seed); out=np.zeros((n,n),np.float32); a=1
    for o in octs:
        g=r.random((o,o)).astype(np.float32); g=np.pad(g,2,mode='wrap')
        k=n//o; b=cv2.resize(g,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC)[2*k:2*k+n,2*k:2*k+n]
        out+=a*b; a*=pw
    return (out-out.min())/(np.ptp(out))
def normal(h,k):
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k; dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k
    z=np.ones_like(h); l=np.sqrt(dx*dx+dy*dy+1); v=np.dstack([z/l,dy/l,-dx/l]); return ((v*.5+.5)*255).astype(np.uint8)  # BGR
# ceramic tiles
def tiles(name,base,grout,n=4):
    img=np.zeros((N,N,3),np.float32); h=np.zeros((N,N),np.float32); k=N//n; r=np.random.default_rng(3)
    y,x=np.mgrid[0:k,0:k]; d=np.minimum(np.minimum(x,k-1-x),np.minimum(y,k-1-y)).astype(np.float32); m=np.clip((d-7)/7,0,1)
    for i in range(n):
        for j in range(n):
            col=np.array(base,np.float32)*(1+r.uniform(-.07,.07)); sl=(slice(i*k,i*k+k),slice(j*k,j*k+k))
            img[sl]=m[...,None]*col+(1-m[...,None])*np.array(grout,np.float32); h[sl]=m
    cv2.imwrite(T+name+'_diff.jpg',np.clip(img[...,::-1]*255,0,255).astype(np.uint8),[1,90]); cv2.imwrite(T+name+'_normal.png',normal(cv2.GaussianBlur(h,(0,0),2,borderType=cv2.BORDER_REFLECT_101),9))
tiles('tile_teal',(.42,.80,.86),(.93,.97,.98)); tiles('tile_purple',(.36,.26,.58),(.62,.52,.85))
cv2.imwrite(T+'water_normal.png',normal(tnoise(N,(8,16,32,64),5),22))
# embers: glowing cracks between dark coals
h=tnoise(N,(8,16,32,64),11); crack=np.exp(-((np.abs(h-.5))/.045)**1.2); hot=np.clip(crack*(.5+tnoise(N,(4,8),12)),0,1)[...,None]
em=hot*np.array([1.,.42,.06])+np.clip(hot-.7,0,1)*2*np.array([0,.45,.3])+np.array([.16,.02,.01])
cv2.imwrite(T+'ember_diff.jpg',np.clip(em[...,::-1]*255,0,255).astype(np.uint8),[1,92])
# brushed steel / baking tray
st=cv2.blur(np.random.default_rng(4).random((N,N)).astype(np.float32),(81,1),borderType=cv2.BORDER_WRAP if False else cv2.BORDER_REFLECT_101); st=(st-st.mean())/st.std()*.03+.62
cv2.imwrite(T+'steel_diff.jpg',np.clip(np.dstack([st*1.02,st,st*.98])*255,0,255).astype(np.uint8),[1,90])
# contrasty painted wood for level 4 = tinted wood floor, handled by material colour

# ---------- skies (equirect, 2048x1024)
def bokeh(name,top,mid,bot,cols,n,seed,lo=.12,hi=.5):
    W,H=2048,1024; t=np.linspace(0,1,H)[:,None]; top,mid,bot=[np.array(v,np.float32) for v in (top,mid,bot)]
    g=np.where(t<.5,top+(mid-top)*(t/.5)**1.3,mid+(bot-mid)*((t-.5)/.5)**.7).astype(np.float32); img=np.repeat(g[:,None,:],W,1)
    r=np.random.default_rng(seed)
    for _ in range(n):
        x=int(r.integers(0,W)); y=int(np.clip(r.normal(.46,.13),.12,.8)*H); R=int(r.uniform(14,62)); col=np.array(cols[r.integers(len(cols))]); a=r.uniform(lo,hi)
        lay=np.zeros((2*R+13,2*R+13),np.float32); cv2.circle(lay,(R+6,R+6),R,.75,-1,cv2.LINE_AA); cv2.circle(lay,(R+6,R+6),R,1,3,cv2.LINE_AA); lay=cv2.GaussianBlur(lay,(0,0),1.6)*a
        ys=np.arange(y-R-6,y+R+7); xs=np.arange(x-R-6,x+R+7)%W; ok=(ys>=0)&(ys<H)
        img[np.ix_(ys[ok],xs)]+=lay[ok][...,None]*col
    img+=r.normal(0,.004,img.shape)
    cv2.imwrite(T+name+'.jpg',np.clip(img[...,::-1]*255,0,255).astype(np.uint8),[1,93])
bokeh('sky_sink',(.28,.66,.86),(.72,.95,.97),(.12,.52,.66),[(1,1,1),(.7,1,1),(1,.95,.7)],110,1,.08,.3)
bokeh('sky_oven',(.10,.02,.03),(.55,.14,.04),(.95,.36,.06),[(1,.5,.1),(1,.3,.05),(1,.75,.25)],120,2)
bokeh('sky_night',(.05,.03,.16),(.32,.14,.48),(.12,.05,.26),[(1,.45,.85),(.45,.6,1),(1,.75,.4),(.6,.4,1)],150,3)

# Gemini art
from PIL import Image
U='/mnt/user-data/uploads/pjg/'
a,b=Image.open(U+'Gemini_Generated_Image.jpeg').convert('RGB'),Image.open(U+'Gemini_Generated_Image2.jpeg').convert('RGB')
for im,n in ((a,'A'),(b,'B')): im.resize((900,506)).save(f'/home/claude/out/prev_{n}.jpg')
print('done')
