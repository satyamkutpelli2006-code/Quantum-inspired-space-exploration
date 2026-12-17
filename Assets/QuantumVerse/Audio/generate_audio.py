import wave
import struct
import math
import random
import os

def create_wav(filename, duration, sample_rate=44100, generator=None):
    num_samples = int(duration * sample_rate)
    with wave.open(filename, 'w') as wav_file:
        wav_file.setnchannels(1) # mono
        wav_file.setsampwidth(2) # 16-bit
        wav_file.setframerate(sample_rate)
        
        for i in range(num_samples):
            t = i / sample_rate
            val = generator(t, duration)
            val = max(-1.0, min(1.0, val))
            sample = int(val * 32767.0)
            wav_file.writeframes(struct.pack('<h', sample))
    print(f"Generated audio: {filename}")

def laser_shot(t, dur):
    # Pitch drop from 1400Hz to 180Hz + frequency modulation + exponential decay
    progress = t / dur
    freq = 1400.0 * math.exp(-progress * 5.0) + 120.0
    mod = math.sin(2.0 * math.pi * 80.0 * t) * 150.0
    phase = 2.0 * math.pi * (freq + mod) * t
    env = math.exp(-progress * 7.0)
    noise = (random.random() * 2.0 - 1.0) * 0.15 * math.exp(-progress * 12.0)
    return (math.sin(phase) + 0.3 * math.sin(phase * 2.0) + noise) * env

def alien_roar(t, dur):
    # Harsh FM synthesis + low-pass roar + tremolo
    progress = t / dur
    freq = 240.0 - 110.0 * math.sin(progress * math.pi)
    mod = math.sin(2.0 * math.pi * 35.0 * t) * 90.0
    carrier = math.sin(2.0 * math.pi * (freq + mod) * t)
    buzz = math.sin(2.0 * math.pi * (freq * 2.7) * t) * 0.4
    growl = (random.random() * 2.0 - 1.0) * 0.25
    env = math.sin(progress * math.pi) ** 0.6 * math.exp(-progress * 1.5)
    return (carrier + buzz + growl) * env * 0.9

def alien_hit(t, dur):
    # Short punchy crunch/splatter
    progress = t / dur
    freq = 320.0 * math.exp(-progress * 12.0) + 60.0
    carrier = math.sin(2.0 * math.pi * freq * t)
    noise = (random.random() * 2.0 - 1.0) * math.exp(-progress * 8.0) * 0.6
    env = math.exp(-progress * 10.0)
    return (carrier * 0.5 + noise) * env

def alien_death(t, dur):
    # Shrieking descending alien death cry
    progress = t / dur
    freq = 800.0 * math.exp(-progress * 2.5) + 80.0
    mod = math.sin(2.0 * math.pi * 45.0 * t) * 160.0
    carrier = math.sin(2.0 * math.pi * (freq + mod) * t)
    noise = (random.random() * 2.0 - 1.0) * 0.3 * math.exp(-progress * 1.8)
    env = math.exp(-progress * 2.0)
    return (carrier + noise) * env * 0.85

def mission_success(t, dur):
    # Sci-fi triumphant 3-tone chime (Major triad: C5, E5, G5, C6)
    progress = t / dur
    note_dur = dur / 4.0
    idx = int(t / note_dur)
    notes = [523.25, 659.25, 783.99, 1046.50]
    freq = notes[min(idx, 3)]
    note_t = t - idx * note_dur
    note_env = math.exp(-note_t * 3.5)
    s = math.sin(2.0 * math.pi * freq * t) + 0.3 * math.sin(2.0 * math.pi * freq * 2.0 * t)
    return s * note_env * 0.7

if __name__ == '__main__':
    audio_dir = r"c:\Users\tusha\OneDrive\Desktop\space exploration\Assets\QuantumVerse\Audio"
    create_wav(os.path.join(audio_dir, "LaserShot.wav"), 0.35, generator=laser_shot)
    create_wav(os.path.join(audio_dir, "AlienRoar.wav"), 1.20, generator=alien_roar)
    create_wav(os.path.join(audio_dir, "AlienHit.wav"), 0.30, generator=alien_hit)
    create_wav(os.path.join(audio_dir, "AlienDeath.wav"), 1.60, generator=alien_death)
    create_wav(os.path.join(audio_dir, "MissionSuccess.wav"), 1.80, generator=mission_success)
    print("All audio assets generated successfully!")
