import sim, sys, json
from sim import run
def report(knobs, kinds=("casual","regular","walker","noWalk"), pay=(False,True)):
    sim.K.update(knobs)
    for k in kinds:
        for pp in pay:
            r,t=run(k,pay=pp)
            g=lambda n: f"{r[n][0]:.0f}" + ("" if r[n][1]>0.99 else f"({r[n][1]*100:.0f}%)") if n in r else "-"
            print(f"{k:8s}{'+PAY' if pp else '    '} zysk/d d30:{g('bank30'):>5} d90:{g('bank90'):>5} | 8gr:{g('8 grządek'):>4} 12gr:{g('12 grządek'):>4} 20gr:{g('20 grządek'):>9} | ulepsz:{g('wszystkie ulepszenia'):>9} | lv10:{g('poziom 10'):>4} lv20:{g('poziom 20'):>4} lv30:{g('poziom 30 (Złoty ogród)'):>9} lv50:{g('poziom 50'):>8} | karnet m1:{t:.0f}")
if __name__=="__main__":
    report(json.loads(sys.argv[1]) if len(sys.argv)>1 else {})
