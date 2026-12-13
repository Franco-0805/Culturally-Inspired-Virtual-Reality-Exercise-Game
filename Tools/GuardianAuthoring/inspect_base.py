from pathlib import Path
import json
p=Path('Tools/GuardianAuthoring/source')
v=[list(map(float,l.split()[1:4])) for l in (p/'base.obj').read_text().splitlines() if l.startswith('v ')]
for n,amount in [('asian-male-young.target',1),('male-athletic.target',.75),('head-age.target',.22),('chin-width.target',.12)]:
 for line in (p/n).read_text().splitlines():
  if not line or line.startswith('#'):continue
  t=line.split();i=int(t[0])
  for j in range(3):v[i][j]+=amount*float(t[j+1])
s=json.loads((p/'default.mhskel').read_text())
def joint(key):
 ids=s['joints'][key];return [round(sum(v[i][j] for i in ids)/len(ids)/10,3) for j in range(3)]
for key in ['root','spine05','spine03','spine01','neck01','head','upperarm01.L','lowerarm01.L','wrist.L','upperleg01.L','lowerleg01.L','foot.L']:
 b=s['bones'][key];print(key,joint(b['head']),joint(b['tail']))
print('bounds',[[min(x[i] for x in v),max(x[i] for x in v)] for i in range(3)])
