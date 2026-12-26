from guide import Pilot, DT, tau, sin, cos, atan2

p = Pilot()
p.command((320,200),[],0.)
assert p.command(None,[],0.) == (0.,0.)
assert p.command(None,[],0.)[1] > 0
assert p.command((315,200),[],.04)[0] > 0
yaw = 0.
for _ in range(150):
    v,w = p.command(None,[],atan2(sin(yaw),cos(yaw)))
    assert v == 0 and 0 <= w <= .48
    yaw += w*DT
assert abs(yaw-tau)<1e-6 and p.state=='ERROR'
assert p.command((320,200),[],0.) == (0.,0.)
print('PASS: stop, reacquisition, full turn, latched error')

