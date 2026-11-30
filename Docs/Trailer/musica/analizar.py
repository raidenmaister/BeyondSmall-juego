# Analiza la pista: golpes, tempo local y energia. Uso: py -3.12 analizar.py <audio> <salida.json>
import sys, json, numpy as np, librosa
ruta, salida = sys.argv[1], sys.argv[2]
y, sr = librosa.load(ruta, sr=22050, mono=True)
hop = 512
env = librosa.onset.onset_strength(y=y, sr=sr, hop_length=hop)
tempo_dyn = librosa.feature.tempo(onset_envelope=env, sr=sr, hop_length=hop, aggregate=None)
_, beats = librosa.beat.beat_track(onset_envelope=env, sr=sr, hop_length=hop, bpm=tempo_dyn, tightness=60)
bt = librosa.frames_to_time(beats, sr=sr, hop_length=hop)
rms = librosa.feature.rms(y=y, frame_length=2048, hop_length=hop)[0]
tr = librosa.frames_to_time(np.arange(len(rms)), sr=sr, hop_length=hop)
on = librosa.onset.onset_detect(onset_envelope=env, sr=sr, hop_length=hop, units='time')
dur = len(y) / sr
seg = []
for s in range(0, int(dur) + 1, 2):
    m = (tr >= s) & (tr < s + 2)
    b = bt[(bt >= s) & (bt < s + 2)]
    seg.append((s, float(20 * np.log10(rms[m].mean() + 1e-9)), len(b)))
json.dump({"dur": dur, "beats": [round(float(x), 3) for x in bt], "onsets": [round(float(x), 3) for x in on]}, open(salida, "w"))
print("dur", round(dur, 2), "beats", len(bt))
for s, db, n in seg: print(f"{s:4d}s {db:6.1f} dB  beats/2s={n}  bpm~{n*30}")
