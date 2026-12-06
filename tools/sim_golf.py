"""Python port of GolfShot.Simulate for tuning (no game needed).
Usage: python3 tools/sim_golf.py
Map model: tee at (0,0), cup at (D,0). Layout 'plain' (unpainted) or 'course':
tee box radius 1.5 at tee, fairway |z|<=2.5 between, green radius 3 around cup, rough elsewhere.
Optional bunker blob and water blob near the line.
"""
import math, random

PUTT = 4.0
PAR3, PAR4 = 14, 28

# v0.8 weather (keep in sync with GolfWeather.cs / GolfShot.cs). Wind blows toward WX['deg'] (0 = +z, 90 = +x).
WX = dict(wind=0.0, deg=90.0, wet=0.0, fog=0.0, snow=0.0)
WIND_CPS, AIR_OFF, AIR_PER_CELL, MAX_DRIFT = 1.4, 6.0, 3.2, 4.5
COMP = (0.35, 0.85); COMP_NOISE = (0.30, 0.10)
WET_ROLL = {'fairway':.5,'tee':.4,'green':.35,'rough':.7,'plain':.3}
def drift(carry):
    if WX['wind'] <= .01 or carry <= .01: return 0.0, 0.0
    air = (AIR_OFF + AIR_PER_CELL*carry)/60
    m = min(WX['wind']*WIND_CPS*air, MAX_DRIFT); r = math.radians(WX['deg'])
    return m*math.sin(r), m*math.cos(r)   # (x, z) in the sim's (x, z) plane
def roll_mult(lie):
    if lie == 'bunker': return 1.0
    m = 1 - WET_ROLL.get(lie, .3)*WX['wet']
    if lie in ('fairway','rough','plain'): m *= 1 - .55*min(max((WX['snow']-.10)/.50,0),1)
    return max(.05, m)

def par_for(d): return 3 if d <= PAR3 else 4 if d <= PAR4 else 5

def lie_at(x, z, D, layout, hazards):
    for (hx, hz, r, kind) in hazards:
        if (x-hx)**2 + (z-hz)**2 <= r*r: return kind
    if layout == 'plain': return 'plain'
    if x*x + z*z <= 1.5**2: return 'tee'
    if (x-D)**2 + z*z <= 3.0**2: return 'green'
    if -1 <= x <= D and abs(z) <= 2.5: return 'fairway'
    return 'rough'

SURF_PUTT = {'green':1.25,'fairway':1,'tee':1,'rough':0.65}
LIE_DIST = {'fairway':1,'green':1,'rough':0.72,'bunker':0.5}
LIE_ACC = {'fairway':1,'green':1,'rough':1.4,'bunker':1.6}
ROLL = {'fairway':1.6,'green':1,'tee':0.8,'rough':0.15,'bunker':0}

def gauss(sd): return random.gauss(0, sd)

def shot(skill, manip, sight, bx, bz, D, n, layout, hazards):
    lie = lie_at(bx, bz, D, layout, hazards)
    painted_tee = lie == 'tee'
    if n == 1: lie = 'tee'
    dx, dz = D-bx, -bz
    d = math.hypot(dx, dz); ux, uz = (dx/d, dz/d) if d > .01 else (1,0)
    if lie != 'bunker' and n > 1 and (d <= PUTT or (lie == 'green' and d <= 7)):
        make = 1 if d < .35 else .85*math.exp(-.55*(d-.5))
        make *= (0.6+0.55*skill) * min(max(manip,.3),1.15) * SURF_PUTT.get(lie,.85)
        make *= 1 - .08*WX['wet']*min(max((d-1.5)/3,0),1)
        if random.random() < min(make,.97): return ('holed', D, 0, 0)
        sm = .8 if lie=='green' else 1.4 if lie=='rough' else 1.1
        leave = d*random.uniform(.15,.5)*sm*(2-min(manip,1)); leave = min(max(leave,.3), d*.7)
        short = random.random() < .5 + .2*WX['wet']
        if short: leave = min(leave*(1+.25*WX['wet']), d*.7)
        s = -1 if short else 1
        a = math.radians(random.uniform(-40,40)); vx, vz = s*ux, s*uz
        rx = vx*math.cos(a)-vz*math.sin(a); rz = vx*math.sin(a)+vz*math.cos(a)
        return ('rest', D+rx*leave, rz*leave, 0)
    maxc = (7.5+5.5*skill)*min(max(.6+.4*manip,.6),1.1)
    ld = (1.08 if painted_tee else 1) if lie=='tee' else LIE_DIST.get(lie,.92)
    if lie == 'rough': ld *= 1 - .12*WX['wet']
    ld *= 1 - .10*WX['fog']
    reach = maxc*ld; pin = d <= reach and not (WX['fog'] > .05 and d > 26)
    cuplie = lie_at(D,0,D,layout,hazards)
    intended = max(d*.6, d-ROLL.get(cuplie,.8)*roll_mult(cuplie)) if pin else reach*random.uniform(.9,1)
    la = (0.85 if painted_tee else .95) if lie=='tee' else LIE_ACC.get(lie,1.1)
    if lie == 'rough': la *= 1 + .15*WX['wet']
    asd = (.08+(1-skill)*.20)*(2.2-1.2*min(max(sight,0),1))*la*(1+.20*WX['fog'])
    dsd = (.08+(1-skill)*.16)*la*(1+.10*WX['fog'])
    if WX['wind'] > .05:
        ex, ez = drift(intended)
        comp = COMP[0] + (COMP[1]-COMP[0])*skill
        noise = COMP_NOISE[0] + (COMP_NOISE[1]-COMP_NOISE[0])*skill
        k = comp*(1+gauss(noise))
        tx, tz = ux*intended - ex*k, uz*intended - ez*k
        tl = math.hypot(tx, tz)
        if tl > .3: ux, uz = tx/tl, tz/tl; intended = min(tl, max(reach, intended)*1.04)
    stuck = False
    if lie=='bunker' and random.random() < .3*(1-.5*skill)*(1-.25*WX['wet']):
        intended = min(intended, random.uniform(.3,1.2)); stuck=True
    if pin and not stuck and d > PUTT:
        ho = (0.008+0.022*skill if n==1 else 0.015+0.035*skill)*min(sight,1)*(1 if d<=PAR3 else .15)/(1+.35*WX['wind'])*(1-.5*WX['fog'])
        if random.random() < ho: return ('holed', D, 0, 0)
    carry = max(.3, intended*(1+gauss(dsd))); ang = gauss(asd)
    sx = ux*math.cos(ang)-uz*math.sin(ang); sz = ux*math.sin(ang)+uz*math.cos(ang)
    wdx, wdz = drift(carry)
    lx, lz = bx+sx*carry+wdx, bz+sz*carry+wdz
    land = lie_at(lx,lz,D,layout,hazards)
    if land == 'water': return ('water', bx, bz, 1)   # drop roughly back at origin side
    fx, fz = lx-bx, lz-bz; fl = math.hypot(fx, fz)
    if fl > .1: sx, sz = fx/fl, fz/fl
    roll = 0 if land=='bunker' else random.uniform(.6,1.3)*ROLL.get(land,.8)*roll_mult(land)
    t = .25; rx, rz = lx, lz
    while t <= roll:
        nx, nz = lx+sx*t, lz+sz*t
        rx, rz = nx, nz
        if lie_at(nx,nz,D,layout,hazards)=='water': return ('water', lx-sx*1.5, lz-sz*1.5, 1)
        if math.hypot(nx-D,nz) < .25 and random.random()<.12: return ('holed',D,0,0)
        t += .25
    return ('rest', rx, rz, 0)

def play(skill, manip, sight, D, layout, hazards=()):
    par = par_for(D); bx=bz=0; n=0
    while True:
        n += 1
        kind, bx, bz, pen = shot(skill, manip, sight, bx, bz, D, n, layout, hazards)
        if kind=='water': n += 1
        if kind=='holed': return n-par, n==1
        if n >= par+5: return 5, False

def report(label, **kw):
    for lvl in (0,5,10,20):
        res=[play(lvl/20, **kw) for _ in range(20000)]
        avg=sum(r[0] for r in res)/len(res); hio=sum(r[1] for r in res)/len(res)
        under=sum(r[0]<0 for r in res)/len(res); eq=sum(r[0]==0 for r in res)/len(res)
        print(f"{label:28s} lvl{lvl:2d}: avg {avg:+.2f} under {under:4.0%} par {eq:4.0%} over {1-under-eq:4.0%} hio {hio:.1%}")

def weather_report():
    """v0.8: average score to par on a 'course' hole under each condition (manip 1, sight 1)."""
    conds = [("dry, calm", {}), ("breeze 60% (any dir)", dict(wind=.6)), ("windy 130%", dict(wind=1.3)),
             ("gale 250%", dict(wind=2.5)), ("soaked ground", dict(wet=1.0)), ("fog", dict(fog=1.0)),
             ("deep snow 0.6", dict(snow=.6))]
    for D in (10, 20, 32):
        for name, kw in conds:
            WX.update(wind=0.0, deg=random.uniform(0,360), wet=0.0, fog=0.0, snow=0.0); WX.update(kw)
            print(f"-- D={D} {name}")
            for lvl in (0, 10, 20):
                res = []
                for _ in range(12000):
                    WX['deg'] = random.uniform(0, 360)   # a random direction each hole
                    res.append(play(lvl/20, manip=1, sight=1, D=D, layout='course')[0])
                print(f"   lvl{lvl:2d}: avg {sum(res)/len(res):+.2f}")
    WX.update(wind=0.0, wet=0.0, fog=0.0, snow=0.0)

if __name__=='__main__':
    random.seed(1)
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == 'weather':
        weather_report(); sys.exit(0)
    for D in (10,20,32):
        report(f"plain D={D}", manip=1, sight=1, D=D, layout='plain')
        report(f"course D={D}", manip=1, sight=1, D=D, layout='course')
    report("course D=20 bunker", manip=1,sight=1,D=20,layout='course',hazards=[(17,0.8,1.5,'bunker')])
    report("course D=20 water", manip=1,sight=1,D=20,layout='course',hazards=[(10,0,1.8,'water')])
    report("plain D=20 manip .5", manip=.5,sight=1,D=20,layout='plain')
    report("plain D=20 sight .3", manip=1,sight=.3,D=20,layout='plain')
