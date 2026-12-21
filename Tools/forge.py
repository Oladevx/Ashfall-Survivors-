"""Bake faceted ring lofts, vertex pigments, material response and rigid joint IDs. Python 3."""
from pathlib import Path
import math,struct,random
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Ashfall/Forge'
out.mkdir(parents=True,exist_ok=True)
ink='191926'; iron='414658'; silver='9aacb4'; gold='e7ab56'; red='ab2030'; hide='583739'; bone='ecd7af'; fire='ff6315'; ice='4ffaff'
def loft(c,*rows,n=8,b=0,mat=None):
    if mat is None:mat=1 if c in (gold,iron,silver) else 2 if c in (fire,ice,'ce69ff','7fff75','ff1635') else 0
    n=max(3,n//2) if low else n
    rings=[]
    for x,y,z,w,d in rows:
        rings.append([(x+w*math.cos(2*math.pi*(i+.5)/n),y,z+d*math.sin(2*math.pi*(i+.5)/n)) for i in range(n)])
    def tri(p,q,r):
        k=rng.uniform(.86,1.06)
        col=[min(255,int(t*k)) for t in bytes.fromhex(c)]+[255]
        for v in (p,q,r):data.extend(struct.pack('<3f4B2f',*v,*col,b,mat))
    for a,h in zip(rings,rings[1:]):
        for i in range(n):tri(a[i-1],h[i-1],h[i]);tri(a[i-1],h[i],a[i])
    for i in range(2,n):tri(rings[0][0],rings[0][i-1],rings[0][i]);tri(rings[-1][0],rings[-1][i],rings[-1][i-1])
def band(c,x,y,z,w,d,h,b=0,n=8):loft(c,(x,y,z,w,d),(x,y+h,z,w,d),n=n,b=b)
def gem(c,x,y,z,w,h,b=0):loft(c,(x,y-h,z,.003,.003),(x,y,z,w,w*.67),(x,y+h,z,.003,.003),n=5,b=b)
def figure(i):
    mara,bram,swarm,fast,tank,mage,mire,elite,boss=[i==j for j in range(9)]
    hero=i<2; bulky=bram or tank or boss; robe=mage or mire; beast=swarm or fast
    cloth=[red,'24445c','67352d','a43416','553b32','6e419b','24685d','911732','7f161c'][i]
    glow=[fire,ice,fire,fire,fire,'ce69ff','7fff75','ff1635',fire][i]
    trim=gold if hero or boss or elite else bone if beast or mire else silver
    armor=hide if beast else iron if not boss else '312934'
    w=.46 if bulky else .23 if beast else .315
    neck=1.32 if beast else 1.63; z=.31 if beast else .03
    for s in (-1,1):
        b=1 if s<0 else 2; a=b+2; x=s*w*.52
        if not robe:
            loft(ink,(x,.09,0,.11,.14),(x,.49,.035,.129,.14),(x,.87,0,.15,.155),b=b)
            loft(armor,(x,.015,.074,.14,.24),(x,.13,.075,.14,.22),(x,.2,0,.102,.12),(x,.48,.025,.15,.17),b=b)
            band(trim,x,.45,.03,.155,.177,.035,b)
            if not low:gem(iron,x,.49,.167,.095,.125,b)
        # Split coat, taper into waist, flared breastplate
        loft(cloth,(x,.12 if robe else .51,-.135,.255,.28),(x,.81,0,.16,.21),(x,1,0,.1,.13),b=5)
        u=s*(w+.084); v=u*1.19; hand=.62 if beast or tank else .93
        loft(armor,(v,hand,.225,.101,.125),(v,hand+.24,.075,.15,.14),(u,neck-.14,0,.134,.15),b=a)
        band(trim,v,hand+.12,.164,.145,.155,.047,a)
        band(ink,v,hand-.045,.246,.112,.14,.177,a)
        if bulky or elite:
            for j in range(3):
                r=(.29 if bulky else .222)-j*.028; y=1.31+j*.114
                band(trim,u,y,0,r,.29,.032,a)
                loft(armor,(u,y+.032,0,r,.29),(u-s*.03,y+.16,0,r*.73,.216),b=a)
            if not hero:
                for j in (-1,0,1):loft(glow if j==0 else iron,(u,1.61,j*.131,.12,.118),(u+s*.24,1.99-abs(j)*.13,j*.162,.002,.002),b=a,n=5)
        else:
            loft(cloth,(v,neck-.45,0,.178,.21),(u,neck-.15,.02,.19,.21),(s*w*.78,neck+.009,0,.099,.119),b=a)
        if beast or mire or tank:
            for j in (-1,0,1):loft(bone if beast else glow,(v+j*.07,hand-.25,.43,.002,.002),(v+j*.07,hand-.09,.32,.05,.05),(v+j*.07,hand+.05,.28,.035,.04),b=a,n=4)
        if not low:
            for j in range(3):gem(trim,u,neck-.18-j*.081,.21,.028,.048,a)
    loft(armor,(0,.76,0,w,.227),(0,.99,0,w*.78,.2),(0,neck-.21,z*.6,w*1.13,.279),(0,neck,z,w*.61,.187))
    band(hide,0,.858,0,w+.02,.244,.119);gem(gold,0,.91,.24,.08,.093)
    for j in range(3):
        y=neck-.23-j*.098
        for s in (-1,1):loft(trim if hero else glow,(0,y-.09,z+.246,.026,.024),(s*w*.73,y+.02,z+.16,.067,.038),n=4)
    gem(glow,0,neck-.162,z+.238,.074,.135)
    # Mantle and wind-swept tails
    if not beast and not tank:
        for s in (-1,1):
            loft(cloth,(s*w*1.65,.22 if s<0 else .4,-.67,.07,.038),(s*w,1,-.4,w,.06),(s*w*.44,1.58,-.145,w*.87,.11),b=5)
            if not low:loft(trim,(s*w*1.65,.32,-.708,.008,.02),(s*w,1,-.46,.03,.02),(s*w*.44,1.55,-.256,.04,.02),b=5)
    band(cloth,0,neck-.131,z,.328,.32,.128)
    hood=mara or mage or mire
    loft(cloth if hood else armor,(0,neck-.04,z,.27,.265),(0,neck+.21,z,.263,.25),(0,neck+.361,z-.041,.197,.203),(0,neck+.44,z-.132,.059,.079),b=6)
    band('c08965' if hero else ink,0,neck+.002,z+.172,.189,.109,.239,6)
    loft(ink if not bram else '777077',(0,neck-.095,z+.235,.053,.055),(0,neck+.125,z+.215,.192,.097),b=6)
    for s in (-1,1):
        loft(ink if hero else glow,(s*.064,neck+.144,z+.293,.043,.015),(s*.103,neck+.184,z+.288,.058,.017),b=6,n=4)
        if not hero:
            h=.8 if boss else .535 if elite or mire else .284
            loft(trim,(s*.177,neck+.194,z,.105,.122),(s*.359,neck+.27,z-.067,.081,.089),(s*(.21+h*.39),neck+.27+h*.55,z-.16,.05,.057),(s*(.2+h*.24),neck+.27+h,z-.28 if not fast else -.89,.004,.004),b=6,n=6)
            if mire or boss:loft(trim,(s*.33,neck+.31,z-.08,.069,.06),(s*.69,neck+.61,z-.09,.002,.003),b=6)
        if fast or swarm:
            for j in range(3):loft(cloth,(s*.15,1.1+j*.09,-.05,.103,.117),(s*.27,1.37+j*.165,-.76+j*.1,.001,.002),n=4)
    if boss or elite:
        for j in range(-2,3):gem(gold,j*.092,neck+.362,z+.164,.069,.414-abs(j)*.086,6)
    if hero or elite or boss or mage:
        x=(w+.084)*1.19
        band(hide,x,.56,.254,.047,.05,1.49 if mage or boss else .585,4)
        band(gold,x,1.061,.254,.217,.062,.072,4)
        gem(glow,x,1.084,.321,.06,.1,4)
        if boss:
            for s in (-1,1):
                for c,d in [(fire,.57),(iron,.5)]:loft(c,(x+s*d,1.31,.25,.01,.02),(x+s*d*.6,1.66,.25,.35,.109),(x+s*d*.6,1.94,.25,.35,.109),(x+s*d,2.29,.25,.01,.02),b=4)
            gem(fire,x,1.86,.36,.144,.31,4)
        elif mage:
            gem(glow,x,2.25,.25,.143,.31,4)
            for s in (-1,1):loft(gold,(x,1.79,.25,.048,.05),(x+s*.23,2.13,.25,.052,.05),(x+s*.23,2.49,.25,.002,.002),b=4)
        else:
            for c,r in [(silver,.116),(glow,.042)]:loft(c,(x,1.12,.25,r,.059),(x,1.97,.35,r*.79,.059),(x,2.36,.423,.002,.003),b=4,n=4)
        if bram:
            for c,k in [(gold,1),(iron,.88)]:loft(c,(-x,.28+.4*(1-k),.43,.051,.07),(-x,.8,.43,.45*k,.12/k),(-x,1.41*k,.43,.475*k,.11/k),(-x,1.56*k,.43,.201,.07/k),b=3)
            gem(ice,-x,1.01,.581,.131,.39,3)

def ruins(i):
    if i==9:
        for s in (-1,1):
            for j in range(6):
                y=j*.81; x=s*3
                band(iron if j%2 else '62606a',x,y,0,.8,.8,.79)
                if j%3==0:band('887563',x,y,0,.94,.94,.135)
            for j in range(7 if s<0 else 5):
                t=j*.19;u=t+.178
                loft('646375',(x*math.cos(t),4.86+3*math.sin(t),0,.65,.717),(x*math.cos(u),4.86+3*math.sin(u),0,.66,.738))
    if i==10:
        for j in range(4):band(iron if j%2 else gold,0,j*.2,0,.69-j*.09,.69-j*.09,.195)
        loft(iron,(0,.8,0,.369,.369),(0,1.23,0,.71,.71));band(fire,0,1.23,0,.655,.655,.068)
        for j in range(7):gem(fire,rng.uniform(-.34,.34),1.49,rng.uniform(-.3,.3),.233,rng.uniform(.42,.88))
    if i==11:
        for j in range(21):
            x=rng.uniform(-2,2);z=rng.uniform(-1,1);r=rng.uniform(.063,.489)
            loft(rng.choice([iron,'796f6b','696471']), (x,-.1,z,r,r*.76),(x+.05,r*.4,z,r*.86,r*.6),(x+.09,r*.57,z,.5*r,.35*r),n=5)
        for j in range(6):
            x=rng.uniform(-1,1);z=rng.uniform(-1,1);loft(bone,(x,.04,z,.058,.066),(x+.04,.1,z,.028,.031),(x+.36,.12,z+.14,.03,.03),(x+.41,.118,z+.14,.061,.068),n=4)
    if i==12:gem(ice,0,0,0,.58,.93)
for i,name in enumerate('mara bram ashling cinderstalker slagbound ashcaller hollowmire cinderelite ashwarden gate pyre relics prism'.split()):
    for low in ([False,True] if i<9 else [False]):
        rng=random.Random(120+i);data=bytearray()
        if i<9:figure(i)
        else:ruins(i)
        (out/(name+('_far' if low else '')+'.bytes')).write_bytes(data)
        print(name,len(data)//72)
