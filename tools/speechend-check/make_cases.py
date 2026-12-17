import numpy as np, scipy.io.wavfile as w, scipy.signal as sg, glob, os
rng=np.random.default_rng(1)
out='cases'; os.makedirs(out,exist_ok=True)
def rms(a): return float(np.sqrt(np.mean(a**2))) if len(a) else 0.0
for f in sorted(glob.glob('clips/raw*.wav')):
    sr,x=w.read(f); x=x.astype(np.float32)/32768
    if sr!=16000: x=sg.resample_poly(x,16000,sr).astype(np.float32)
    idx=np.nonzero(np.abs(x)>0.01)[0]; x=x[idx[0]:idx[-1]+1]; x=x/np.max(np.abs(x))*0.4
    fl=480; n=len(x)//fl; fr=np.sqrt((x[:n*fl].reshape(n,fl)**2).mean(1)); speech=np.sort(fr)[int(n*.9)]
    s=os.path.basename(f)[3:-4]
    lead=np.zeros(int(0.4*16000),np.float32)
    for noise in (0.0,0.003,0.01):
        def save(name,y):
            if noise: y=y+rng.normal(0,noise,len(y))
            w.write(f'{out}/{name}_s{s}_n{noise}.wav',16000,(np.clip(y,-1,1)*32767).astype(np.int16))
        for p in (0.06,0.12,0.25,0.4): save(f'whole_pause{int(p*1000)}',np.concatenate([lead,x,np.zeros(int(p*16000))]))
        for k,c in enumerate(rng.integers(int(len(x)*.3),len(x)-1600,8)):
            last=rms(x[c-1600:c])  # last 100 ms before letting go, clean
            kind='cut' if last>0.3*speech else ('pausecut' if last<0.1*speech else 'edgecut')
            save(f'{kind}{k}',np.concatenate([lead,x[:c]]))
for noise in (0.0,0.003,0.02):
    y=rng.normal(0,noise,3*16000) if noise else np.zeros(3*16000)
    w.write(f'{out}/whole_silence_n{noise}.wav',16000,(y*32767).astype(np.int16))
