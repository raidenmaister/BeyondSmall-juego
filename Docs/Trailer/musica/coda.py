import json, numpy as np, librosa
y, sr = librosa.load("musica_trailer.wav", sr=22050, mono=True)
T = json.load(open("tiempos.json")); t0 = T["secciones"][3]["inicio"]
hop = 256
env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
on = librosa.onset.onset_detect(onset_envelope=env, sr=sr, hop_length=hop, units='frames', delta=0.15)
rms = librosa.feature.rms(y=y, hop_length=hop)[0]
print("coda desde", t0)
for f in on:
    t = f * hop / sr
    if t >= t0 - 0.5: print(f"{t:6.2f} fuerza={env[f]:5.1f} dB={20*np.log10(rms[min(f+3,len(rms)-1)]+1e-9):5.1f}")
print("pulsos coda:", [p for p in T["pulsos"] if p >= t0])
for s in np.arange(0, len(y)/sr, 2.0):
    a, b = int(s*sr/hop), int((s+2)*sr/hop); print(f"{s:4.0f}s {20*np.log10(rms[a:b].mean()+1e-9):6.1f} dB")
