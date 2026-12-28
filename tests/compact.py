"""Group 56-bit keys by low bits. Preserve all remaining bits and counts."""
from array import array
from pathlib import Path
import struct,sys

def pack(table):
    assert sys.byteorder=='little'
    bits=max(16,len(table).bit_length()-5)
    size=1<<bits
    counts=array('I',[0])*(size+1)
    for v in table:
        if v:counts[(v&(size-1))+1]+=1
    for i in range(size):counts[i+1]+=counts[i]
    head=struct.pack('<4sI',b'RPK1',bits)+counts.tobytes()
    data=bytearray(counts[-1]*6)
    mask=(1<<56)-1
    for v in table:
        if not v:continue
        i=v&(size-1)
        at=counts[i]*6
        counts[i]+=1
        data[at:at+6]=((v&mask)>>bits).to_bytes(5,'little')+bytes([v>>56])
        assert int.from_bytes(data[at:at+5],'little')<<bits|i|(data[at+5]<<56)==v
    return head+data

if __name__=='__main__':
    for name in ('dialogue','pairs','window'):
        path=Path('data',name+'.bin')
        raw=path.read_bytes()
        if raw.startswith(b'RPK1'):continue
        result=pack(array('Q',raw))
        print(name,len(raw),len(result),(len(result)-8-4*((1<<result[4])+1))//6)
        path.write_bytes(result)
