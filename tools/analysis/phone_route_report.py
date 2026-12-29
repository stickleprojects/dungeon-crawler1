import re
import sys
import collections
import math
d=sys.argv[1]
fr=[];cam=[]
for l in open(d+'/log.txt',errors='ignore'):
    m=re.search(r'FRAMES (\d+) avg ([\d.]+)ms worst ([\d.]+)ms over20 (\d+) over33 (\d+) maxTicks (\d+) camDeltaMax ([\d.]+)px drawCpuWorst ([\d.]+)ms',l)
    if m: fr.append(m.groups())
    m=re.search(r'CAM (-?\d+) (-?\d+) (-?\d+) (-?\d+) lag (-?[\d.]+) (-?[\d.]+) t (\d+)',l)
    if m: g=m.groups(); cam.append((int(g[0]),int(g[1]),int(g[2]),int(g[3]),float(g[4]),float(g[5])))
fr=fr[2:]  # skip startup windows
print(d.split('/')[-1],'| windows',len(fr),'avg %.1f worst %.1f over20 %d over33 %d maxTicks %d'%(sum(float(f[1]) for f in fr)/len(fr),max(float(f[2]) for f in fr),sum(int(f[3]) for f in fr),sum(int(f[4]) for f in fr),max(int(f[5]) for f in fr)))
mv=[i for i in range(1,len(cam)) if cam[i][:2]!=cam[i-1][:2]]
seg=cam[mv[0]:mv[-1]+1]
st=[max(abs(seg[i][0]-seg[i-1][0]),abs(seg[i][1]-seg[i-1][1])) for i in range(1,len(seg))]
print('  camera step (max axis, phys px) over moving segment:',sorted(collections.Counter(st).items()))
lag=[math.hypot(c[4],c[5]) for c in seg]
print('  lag phys px: max %.1f, mean %.1f, frames with lag>3px: %d of %d'%(max(lag),sum(lag)/len(lag),sum(l>3 for l in lag),len(lag)))
# settle: after each moving stretch ends (hero stops), frames until lag<0.3 internal*... use 3 phys px
hero=[c[2:4] for c in cam]; runs=[];i=1
still=[hero[i]==hero[i-1] for i in range(1,len(hero))]
# settle = after hero sprite has stood still for 10 frames, how many further frames lag>3px
settle=[];i=0
while i<len(still)-12:
    if all(still[i:i+1]) and not any(still[max(0,i-1):i]) : pass
    i+=1
cnt=0;best=0
for k in range(len(cam)):
    if k>=10 and all(still[k-10:k]):
        cnt = cnt+1 if math.hypot(cam[k][4],cam[k][5])>3 else 0
        best=max(best,cnt)
    else: cnt=0
print('  longest run of frames with lag>3px after hero stood still 10 frames: %d'%best)
