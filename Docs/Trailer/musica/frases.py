# Busca el pulso real (negras) por tramos y agrupa en frases de 16 pulsos. Imprime tiempos y nota dominante.
import sys, numpy as np, librosa
y, sr = librosa.load(sys.argv[1], sr=22050, mono=True)
hop = 256
env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
on = librosa.onset.onset_detect(onset_envelope=env, sr=sr, hop_length=hop, units='time', backtrack=False)
print("primeros onsets:", np.round(on[:40], 2))
chroma = librosa.feature.chroma_cqt(y=y, sr=sr, hop_length=hop)
notas = "C C# D D# E F F# G G# A A# B".split()
def nota(t, d=0.25):
    a, b = librosa.time_to_frames([t, t + d], sr=sr, hop_length=hop)
    return notas[int(chroma[:, a:b + 1].mean(axis=1).argmax())]
# tempo local por autocorrelacion en ventanas de 6 s
for t0 in range(0, 146, 6):
    a, b = librosa.time_to_frames([t0, t0 + 6], sr=sr, hop_length=hop)
    tp = librosa.feature.tempo(onset_envelope=env[a:b], sr=sr, hop_length=hop, start_bpm=120)[0]
    print(f"{t0:4d}s tempo~{tp:6.1f}  nota {nota(t0)}")
