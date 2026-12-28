"""Build a compact integer-split ensemble for the local C# runtime."""
import math, struct, sys
from pathlib import Path
sys.path.insert(0,'artifacts/boost/lib')
import numpy as np
import lightgbm as gb

root=Path('artifacts/boost')
width=47
data=np.memmap(root/'rows.bin',dtype=np.uint8,mode='r').reshape(-1,width+1)
# Keep every positive. Drop only a deterministic subset of the abundant
# short-word negatives. Restore their weight for calibrated log odds.
rng=np.random.default_rng(8143)
sample=[]
for i in range(0,len(data),200000):
    batch=data[i:i+200000]
    sample.append(batch[(batch[:,0]!=0)|(batch[:,2]>5)|(rng.random(len(batch))<.23)])
table=np.concatenate(sample)
del sample
weight=np.where((table[:,0]==0)&(table[:,2]<=5),1/.23,1).astype('f')
print('all rows',len(data),'sample',len(table),'positive',table[:,0].sum(),flush=True)
params=dict(objective='binary',num_leaves=35,min_data_in_leaf=125,learning_rate=.13,
            max_bin=128,num_threads=6,force_col_wise=True,verbosity=-1,seed=822)
model=gb.train(params,gb.Dataset(table[:,1:],label=table[:,0],weight=weight),num_boost_round=114)
starts=[]
nodes=[]
def emit(node):
    if 'leaf_value' in node:
        nodes.append((-1,0,0,node['leaf_value']))
        return
    assert node['decision_type']=='<='
    slot=len(nodes)
    nodes.append(None)
    emit(node['left_child'])
    nodes[slot]=(node['split_feature'],math.floor(node['threshold']),len(nodes),0)
    emit(node['right_child'])
for tree in model.dump_model()['tree_info']:
    starts.append(len(nodes))
    emit(tree['tree_structure'])
file=struct.pack('<4siii',b'RBT1',width,len(starts),len(nodes))+np.asarray(starts,dtype='<i4').tobytes()+b''.join(struct.pack('<iiif',*row) for row in nodes)
# Check numerical parity after integer threshold conversion and float32 rounding.
test=table[::max(1,len(table)//5000),1:]
expected=model.predict(test,raw_score=True,num_threads=4)
decoded=list(struct.iter_unpack('<iiif',file[16+4*len(starts):]))
def score(x):
    value=0
    for i in starts:
        while True:
            col,threshold,right,leaf=decoded[i]
            if col<0:
                value+=leaf
                break
            i=i+1 if int(x[col])<=threshold else right
    return value
delta=np.max(np.abs(expected-np.array([score(x) for x in test])))
assert delta<1e-5,delta
Path('data/boost.bin').write_bytes(file)
print('trees',len(starts),'nodes',len(nodes),'size',len(file),'max deviation',delta)
