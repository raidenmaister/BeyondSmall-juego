import sys, json, numpy as np, librosa
y, sr = librosa.load(sys.argv[1], sr=22050, mono=True)
hop = 256
env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
# prior de tempo: 106 hasta 55 s, sube lineal a 158 en 96 s, 172->200 hasta 130, luego libre
fr = np.arange(len(env)); t = librosa.frames_to_time(fr, sr=sr, hop_length=hop)
bpm = np.interp(t, [0, 55, 96, 100, 130, 153], [106, 112, 158, 172, 200, 200])
_, beats = librosa.beat.beat_track(onset_envelope=env, sr=sr, hop_length=hop, bpm=bpm, tightness=100, trim=False)
bt = librosa.frames_to_time(beats, sr=sr, hop_length=hop)
print("n beats", len(bt))
chroma = librosa.feature.chroma_cqt(y=y, sr=sr, hop_length=hop)
C = librosa.util.sync(chroma, beats, aggregate=np.median)  # columnas = intervalos entre pulsos
C = C / (np.linalg.norm(C, axis=0, keepdims=True) + 1e-9)
n = C.shape[1]
sim = np.array([float(C[:, i] @ C[:, i + 16]) if i + 16 < n else 0 for i in range(n)])
win = np.array([sim[i:i + 16].mean() for i in range(n)])
rms = librosa.feature.rms(y=y, hop_length=hop)[0]
for i in range(0, len(bt)):
    if i % 4 == 0:
        iv = (bt[min(i + 4, len(bt) - 1)] - bt[i]) / 4
        print(f"b{i:3d} t={bt[i]:7.2f} bpm={60/iv if iv>0 else 0:5.0f} simWin={win[i + 1] if i + 1 < n else 0:.2f} dB={20*np.log10(rms[beats[i]]+1e-9):.0f}")
json.dump([round(float(x), 3) for x in bt], open("pulsos_original.json", "w"))
