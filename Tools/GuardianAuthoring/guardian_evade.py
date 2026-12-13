"""Lateral guard steps for the arena fighter. Mastered at 0.50 s and 0.68 m.
Root motion is applied by ArenaDuel so the body collider travels with the rig.
These shoe targets subtract that exact curve to keep each planted sole still.
"""
def evade_step(name,t):
    g=guard()
    side=1 if name=='StepLeft' else -1
    progress=ease((t-.035)/.79)
    root=.68*side*progress
    shift=math.sin(math.pi*t)**2
    settle=math.sin(math.pi*min(1,t/.42))**2
    land=math.sin(math.pi*max(0,min(1,(t-.48)/.52)))**2
    # The lead shoe clears first, the trailing leg pushes, then follows.
    for tag,sign in [('l',1),('r',-1)]:
        lead=sign==side
        u=max(0,min(1,(t-(.01 if lead else .34))/(.53 if lead else .56)))
        lift=math.sin(u*math.pi)**2
        g[tag+'f']+=v(.68*side*ease(u)-root,.084*lift, (.025 if lead else -.025)*lift)
    # Compress before takeoff and after landing. Keep wrists in front of
    # the chest during the lean and guard the face as weight changes sides.
    h=-.075*settle-.115*shift-.045*land
    lean=side*(.042*settle-.025*land)
    g['hip']+=v(lean,h,-.022*shift)
    g['pelvis']+=Vector((2,side*7,side*2))*shift
    g['angle']+=Vector((5,-side*11,side*8))*shift
    for tag,sign in [('l',1),('r',-1)]:
        g[tag+'h']+=v(lean+side*.07*shift-sign*.026*shift,h+.10*shift,.044*shift)
    return g
