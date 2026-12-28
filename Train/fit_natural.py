"""Train two compact classifiers from disjoint groups of candidates."""
import sys,struct,math
from pathlib import Path
sys.path.insert(0,'artifacts/boost/lib')
import numpy as np
import lightgbm as gb

def fit(x,y,name,trees,leaves):
    params=dict(objective='binary',num_leaves=leaves,min_data_in_leaf=42,learning_rate=.13,
                max_bin=128,num_threads=6,force_col_wise=True,verbosity=-1,seed=1093)
    model=gb.train(params,gb.Dataset(x,label=y),num_boost_round=trees)
    starts=[]
    nodes=[]
    def emit(node):
        if 'leaf_value' in node:
            nodes.append((-1,0,0,node['leaf_value']))
            return
        assert node['decision_type']=='<='
        pos=len(nodes)
        nodes.append(None)
        emit(node['left_child'])
        nodes[pos]=(node['split_feature'],math.floor(node['threshold']),len(nodes),0)
        emit(node['right_child'])
    for tree in model.dump_model()['tree_info']:
        starts.append(len(nodes))
        emit(tree['tree_structure'])
    file=struct.pack('<4siii',b'RBT1',x.shape[1],len(starts),len(nodes))+np.asarray(starts,dtype='<i4').tobytes()+b''.join(struct.pack('<iiif',*row) for row in nodes)
    decoded=list(struct.iter_unpack('<iiif',file[16+4*len(starts):]))
    def score(row):
        value=0
        for i in starts:
            while True:
                col,threshold,right,leaf=decoded[i]
                if col<0:
                    value+=leaf
                    break
                i=i+1 if int(row[col])<=threshold else right
        return value
    test=x[::max(1,len(x)//2500)]
    error=np.max(np.abs(model.predict(test,raw_score=True,num_threads=4)-np.array([score(x) for x in test])))
    assert error<1e-5
    Path('data',name+'.bin').write_bytes(file)
    print(name,len(x),len(nodes),len(file),error,flush=True)
    return model

if __name__=="__main__":
    data=np.memmap('artifacts/real010/features.bin',dtype=np.uint8,mode='r').reshape(-1,46)
    starts=np.flatnonzero(data[:,4]==0)
    cut=starts[len(starts)*3//4]
    rank=fit(data[:cut,1:],data[:cut,0],'natural',96,31)
    items=data[cut:]
    scores=rank.predict(items[:,1:],raw_score=True,num_threads=6)
    indices=np.flatnonzero(items[:,4]==0)
    examples=[]
    for i,end in zip(indices,list(indices[1:])+[len(items)]):
        best=i+1+int(np.argmax(scores[i+1:end]))
        alternative=max(scores[i:best].max(),scores[best+1:end].max(initial=-1e9))
        values=np.clip(np.floor(128+8*np.array([scores[best],scores[best]-alternative,scores[best]-scores[i]])),0,255)
        examples.append([*items[best],*values])
    rows=np.array(examples,dtype=np.uint8)
    fit(rows[:,1:],rows[:,0],'confidence',64,15)
