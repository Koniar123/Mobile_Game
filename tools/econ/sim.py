import random, math, statistics, json, sys
K=dict(every=200, seedret=0.35, plotx=1.0, upx=1.0, sellx=1.0, streakmax=30, xptier=70, stall=0.1, goalseeds=2, orderx=1.8, lvx=1.0)
# ---- dane z gry ----
FL = [  # id, rarity, days, harvest, sell, season(0=any) - sezony pomijamy (średnio dostępne)
("Aster",0,3,3,5),("BoP",2,6,2,28),("Bluebell",0,3,2,5),("Chamomile",0,3,2,4),("XRose",1,4,2,14),("Poppy",0,3,2,4),
("Cornflower",1,4,2,8),("Crocus",0,2,3,5),("Daisy",0,2,2,3),("Dandelion",0,2,2,3),("Edelweiss",2,6,2,26),
("Forget",1,4,2,8),("Gentian",1,5,2,12),("Heather",1,5,2,10),("Hibiscus",0,3,2,7),("Lily",2,6,2,24),("Marigold",2,5,2,18),
("Orchid",1,5,2,15),("Pansy",0,2,2,4),("Poinsettia",1,4,2,14),("Rose",1,4,2,12),("Snowdrop",0,2,2,5),("Sunflower",0,3,2,6),
("Tulip",0,3,3,5),("WaterLily",1,4,2,13),("Anemone",1,4,2,9),("YIris",0,3,2,5)]
TROP = {"BoP","Hibiscus","Orchid","Poinsettia"}
PLOT_PRICES = [30,60,100,150,220,300,400,520,650,800,1000,1200,1450,1700,2000,2400]
NEW_PLOTS = [40,80,140,220,320,450,600,800,1050,1350,1700,2100,2600,3200,3900,4700]
UP_BASE = [30,20,30,40,15]  # soil, thumb, boots, stall, can
def up_cost(i,l): return round(UP_BASE[i]*K["upx"]*1.9**l)
ODDS = [[.75,.22,.03],[.60,.32,.08],[.45,.40,.15]]
def need(L): return round((30+25*L)*(1+L/K["lvx"]))
def streak_bonus(s): return min(K["streakmax"], 30 if s>=30 else 20 if s>=14 else 10 if s>=7 else 5 if s>=3 else 0)
STEPS=[3,7,14,30,60,100,180,365]
def grow(first,l): f=1 if l==0 else 3 if l==1 else 7.5*2**(l-2); return max(1,round(first*f))

class P:
    def __init__(s, kind, pay=False):
        s.k=kind; s.pay=pay
        s.petals=0; s.plots=[None]*4; s.seeds={}; s.flowers={}
        s.up=[0]*5; s.xp=0; s.level=1; s.passxp=0; s.streak=0; s.best=0; s.freezes=0
        s.atlas=set(); s.chests=0; s.harv=0; s.sold=0; s.km=0.0; s.orders=0; s.perfect=0; s.golden=0
        s.jl=[0]*8; s.skins=0; s.spent_money=0; s.log={}
        s.add_seed("Chamomile",3); s.add_seed("Poppy",3)
        s.walkxp=0
        s.earned=0
    def __setattr__(s,k,v):
        if k=="petals" and "petals" in s.__dict__ and v>s.__dict__["petals"]: s.__dict__["earned"]=s.__dict__.get("earned",0)+v-s.__dict__["petals"]
        object.__setattr__(s,k,v)
    def add_seed(s,f,n=1): s.seeds[f]=s.seeds.get(f,0)+n
    def pick(s,tier):
        o=ODDS[tier]; r=random.random(); rar=0 if r<o[0] else 1 if r<o[0]+o[1] else 2
        pool=[f for f in FL if f[1]==rar and (s.level>=8 or f[0] not in TROP)]
        return random.choice(pool)[0]
    def addxp(s,x):
        s.xp+=x; s.passxp+=x
        while s.level<50 and s.xp>=need(s.level):
            s.xp-=need(s.level); s.level+=1
            s.petals+=10+2*s.level; s.chests+= 3 if s.level%10==0 else 1
    def chest(s):
        for slot in range(3):
            r=random.random()*100
            if r<55: s.petals+=random.randint(4,12)
            elif r<70: s.add_seed(s.pick(0))
            elif r<78: s.add_seed(s.pick(1) if True else None)
            elif r<88: s.freezes+=1
            elif r<95: pass  # amulet: lepsze znaleziska (pomijamy)
            elif r<98: s.add_seed(s.pick(2))
            else: s.petals+=60

FD={f[0]:f for f in FL}

def simulate(kind, days=180, pay=False, seed=None):
    if seed is not None: random.seed(seed)
    cfg = {"casual":   dict(open=0.80, km=(0.8,1.8), care=2, perfect=0.3, orders=1),
           "regular":  dict(open=0.95, km=(1.5,3.5), care=3, perfect=0.5, orders=2),
           "walker":   dict(open=0.98, km=(4,8),     care=4, perfect=0.6, orders=3),
           "noWalk":   dict(open=0.95, km=(0.1,0.4), care=3, perfect=0.5, orders=2)}[kind]
    p=P(kind,pay)
    if pay:  # pakiet startowy w dniu 3
        pass
    milestones={}
    for day in range(1,days+1):
        if pay and day==3:
            p.petals+=800; p.freezes+=3; p.chests+=2; [p.add_seed(p.pick(2)) for _ in range(3)]
        opened = random.random()<cfg["open"]
        # --- noc: rośliny bez wody tracą serca ---
        if not opened:
            if p.freezes>0: p.freezes-=1
            else: p.streak=0
            for pl in p.plots:
                if pl: pl["hearts"]-=1
                if pl and pl["hearts"]<=0: pl["dead"]=True
            continue
        p.streak+=1; p.best=max(p.best,p.streak)
        if p.streak in (7,): p.add_seed(p.pick(1))
        if p.streak==14: [p.add_seed(p.pick(1)) for _ in range(2)]
        if p.streak%30==0: [p.add_seed(p.pick(1)) for _ in range(3)]
        # --- spacer ---
        km=random.uniform(*cfg["km"]); km=min(km,15); p.km+=km
        every=max(80,K["every"]-20*p.up[2])/1000
        finds=int(km/every)
        for i in range(finds):
            m=(i+1)*every
            p.add_seed(p.pick(0 if m<1 else 1 if m<3 else 2))
        if km>=2:
            p.add_seed(p.pick(1))
            if K["goalseeds"]>1: p.add_seed(p.pick(0))
        p.chests+=sum(1 for c in (1,3,5) if km>=c)
        p.addxp(int(km*1000/100))
        p.chests+=1  # darmowa skrzynka dnia
        # --- zbiór i podlewanie ---
        for i,pl in enumerate(p.plots):
            if pl and pl.get("dead"):
                p.plots[i]=None; continue
            if pl and pl["w"]>=FD[pl["f"]][2]:
                f=FD[pl["f"]]
                n=max(1,f[3]*pl["hearts"]//3)+min(p.up[0],3)+max(0,p.up[0]-3)//2+pl["perf"]//2
                p.flowers[f[0]]=p.flowers.get(f[0],0)+n; p.harv+=n; p.atlas.add(f[0])
                if pl["hearts"]==3 and random.random()<K["seedret"]+0.08*min(p.up[1],3)+0.04*max(0,p.up[1]-3): p.add_seed(f[0])
                if random.random()<0.04+0.01*pl["perf"]: p.petals+=f[4]*10; p.golden+=1; p.addxp(20)
                p.addxp(4+3*f[1]); p.plots[i]=None
        for i,pl in enumerate(p.plots):
            if pl is None:
                avail=[f for f,n in p.seeds.items() if n>0]
                if not avail: continue
                f=max(avail,key=lambda x:FD[x][4]*FD[x][3]/FD[x][2])
                p.seeds[f]-=1; p.plots[i]={"f":f,"w":0,"hearts":3,"perf":0}; p.addxp(1)
            pl=p.plots[i]
            pl["w"]+=1; pl["hearts"]=min(3,pl["hearts"]+0)
            if random.random()<cfg["perfect"]: pl["perf"]+=1; p.perfect+=1; p.addxp(2)
            p.addxp(2)
        # --- self care ---
        p.petals+=3*cfg["care"]; p.addxp(3*cfg["care"])
        # --- zamówienia (od poz. 4) i sprzedaż ---
        mult=K["sellx"]*(1+streak_bonus(p.streak)/100)*(1+K["stall"]*min(p.up[3],3)+0.05*max(0,p.up[3]-3))
        if p.level>=4:
            for k in range(cfg["orders"]):
                have=[f for f,n in p.flowers.items() if n>=2]
                if not have: break
                f=random.choice(have); cnt=2 if FD[f][1]==0 else 1
                p.flowers[f]-=cnt; val=cnt*FD[f][4]
                p.petals+=round(val*K["orderx"])+4*(k+1); p.orders+=1; p.sold+=cnt; p.addxp(15)
                if k==2: p.add_seed(p.pick(1))
        tot=0
        for f,n in p.flowers.items():
            tot+=round(FD[f][4]*mult)*n; p.sold+=n
        p.flowers={}
        if tot: p.petals+=tot; p.addxp(max(1,min(40,tot//5)))
        # --- skrzynki ---
        while p.chests>0: p.chests-=1; p.chest()
        # --- dziennik ---
        vals=[p.harv,p.sold,int(p.km),p.perfect,p.orders,p.best,len(p.atlas),p.golden]
        firsts=[10,20,2,5,3,None,None,1]
        for g in range(8):
            l=p.jl[g]
            th = STEPS[l] if g==5 else (3+3*l if g==6 else grow(firsts[g],l))
            if g==6 and th>27: continue
            if vals[g]>=th:
                p.jl[g]+=1; p.petals+=20+15*l; p.addxp(10)
                if l%3==2: p.add_seed(p.pick(1))
        # --- wydatki: grządka > ulepszenie > skórki ---
        for _ in range(5):
            np_=len(p.plots)
            if np_<20 and p.petals>=round((NEW_PLOTS if K["plotx"]=="new" else PLOT_PRICES)[np_-4]*(1 if K["plotx"]=="new" else K["plotx"])):
                p.petals-=round((NEW_PLOTS if K["plotx"]=="new" else PLOT_PRICES)[np_-4]*(1 if K["plotx"]=="new" else K["plotx"])); p.plots.append(None); p.addxp(10); continue
            cheapest=min(((up_cost(i,p.up[i]),i) for i in range(5) if p.up[i]<8), default=None)
            if cheapest and p.petals>=cheapest[0] and (np_>=20 or cheapest[0]<(NEW_PLOTS if K["plotx"]=="new" else PLOT_PRICES)[np_-4]*0.6):
                p.petals-=cheapest[0]; p.up[cheapest[1]]+=1; continue
            break
        if p.freezes<1 and p.petals>200: p.petals-=25; p.freezes+=1
        # --- kamienie milowe ---
        def mark(name,cond):
            if cond and name not in milestones: milestones[name]=day
        if day in (30,90): milestones[f"bank{day}"]=p.earned
        mark("8 grządek",len(p.plots)>=8); mark("12 grządek",len(p.plots)>=12); mark("20 grządek",len(p.plots)>=20)
        mark("poziom 10",p.level>=10); mark("poziom 20",p.level>=20); mark("poziom 30 (Złoty ogród)",p.level>=30); mark("poziom 50",p.level>=50)
        mark("atlas 20 gat.",len(p.atlas)>=20); mark("atlas 27 gat.",len(p.atlas)>=27)
        mark("wszystkie ulepszenia",all(u>=8 for u in p.up))
        if day==30: milestones["pass_tiers_m1"]=min(30,p.passxp//K["xptier"])
        if day%30==0: p.passxp=0
        if day==30: milestones["petals_earned_30"]=None
    return p, milestones

def run(kind, n=120, pay=False):
    res={}
    tiers=[]
    for i in range(n):
        p,m=simulate(kind,pay=pay,seed=i*7+1)
        tiers.append(m.get("pass_tiers_m1",0))
        for k,v in m.items():
            if k.startswith("pass") or k.startswith("petals"): continue
            if k.startswith("bank"): res.setdefault(k,[]).append(v/int(k[4:])); continue
            res.setdefault(k,[]).append(v)
    out={}
    for k,v in res.items():
        reached=len(v)/n
        out[k]=(statistics.median(v), reached)
    return out, statistics.median(tiers)

if __name__=="__main__":
    allres={}
    for kind in ["casual","regular","walker","noWalk"]:
        for pay in [False,True]:
            r,t=run(kind,pay=pay)
            allres[f"{kind}{'_pay' if pay else ''}"]={"milestones":r,"pass_tiers_month1":t}
            print(kind,"PAY" if pay else "", "pass tiers m1:",t)
            for k in ["8 grządek","12 grządek","20 grządek","poziom 10","poziom 20","poziom 30 (Złoty ogród)","poziom 50","atlas 20 gat.","atlas 27 gat.","wszystkie ulepszenia"]:
                if k in r: print(f"   {k:28s} dzień {r[k][0]:>5}  (osiąga {r[k][1]*100:.0f}% w 180 dni)")
                else: print(f"   {k:28s} --- nie w 180 dni")
    json.dump(allres,open("result.json","w"),default=str)
