import sys, json, numpy as np, librosa
y, sr = librosa.load(sys.argv[1], sr=22050, mono=True)
hop = 256
bt = np.array(json.load(open("pulsos_original.json")))
beats = librosa.time_to_frames(bt, sr=sr, hop_length=hop)
chroma = librosa.feature.chroma_cqt(y=y, sr=sr, hop_length=hop)
C = librosa.util.sync(chroma, beats, aggregate=np.median)[:, 1:]
notas = "C C# D D# E F F# G G# A A# B".split()
for i in range(0, 300, 16):
    print(f"b{i:3d} t={bt[i]:7.2f}", " ".join(f"{notas[int(C[:, j].argmax())]:2s}" for j in range(i, min(i + 16, C.shape[1]))))
