using Microsoft.Xna.Framework.Audio;
using System;

namespace Battleground3D;

public class SoundManager : IDisposable
{
    private SoundEffect playerShot;
    private SoundEffect enemyShot;
    private SoundEffect hitMarker;
    private SoundEffect reloadSound;
    private SoundEffect emptyClick;
    private SoundEffect pickupChime;

    public bool IsMuted { get; set; } = false;

    public SoundManager()
    {
        try
        {
            playerShot = BuildRifleShot(22050, 0.22f, 155f, 38f, 16f, 0.65f);
            enemyShot = BuildRifleShot(22050, 0.17f, 210f, 55f, 22f, 0.42f);
            hitMarker = BuildHitMarker(22050);
            reloadSound = BuildReloadSound(22050);
            emptyClick = BuildEmptyClick(22050);
            pickupChime = BuildPickupChime(22050);
        }
        catch
        {
            // Safe fallback if running on a system without an active audio output device
        }
    }

    public void PlayPlayerShot()
    {
        if (!IsMuted) playerShot?.Play(0.75f, 0f, 0f);
    }

    public void PlayEnemyShot(float distance)
    {
        if (IsMuted || enemyShot == null) return;
        float volume = Math.Clamp(1f - (distance / 260f), 0.12f, 0.55f);
        enemyShot.Play(volume, -0.08f, 0f);
    }

    public void PlayHitMarker()
    {
        if (!IsMuted) hitMarker?.Play(0.8f, 0.05f, 0f);
    }

    public void PlayReload()
    {
        if (!IsMuted) reloadSound?.Play(0.7f, 0f, 0f);
    }

    public void PlayEmptyClick()
    {
        if (!IsMuted) emptyClick?.Play(0.6f, 0f, 0f);
    }

    public void PlayPickup()
    {
        if (!IsMuted) pickupChime?.Play(0.65f, 0f, 0f);
    }

    private static SoundEffect BuildRifleShot(int sampleRate, float duration, float startFreq, float endFreq, float noiseDecay, float gain)
    {
        int sampleCount = (int)(sampleRate * duration);
        byte[] buffer = new byte[sampleCount * 2];
        Random rng = new Random(42);

        double phase = 0.0;
        double filteredNoise = 0.0;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = (float)i / sampleCount;

            // Pitch-dropping low-end punch
            double freq = startFreq + (endFreq - startFreq) * Math.Pow(progress, 0.45);
            phase += 2.0 * Math.PI * freq / sampleRate;
            double body = Math.Sin(phase) * Math.Exp(-t * 26.0) * 0.85;

            // Filtered gunpowder crack
            double rawNoise = (rng.NextDouble() * 2.0 - 1.0);
            filteredNoise = filteredNoise * 0.42 + rawNoise * 0.58;
            double crack = filteredNoise * Math.Exp(-t * noiseDecay);

            // Initial supersonic snap
            double snap = (t < 0.012f) ? (1.0 - t / 0.012f) * rawNoise * 0.9 : 0.0;

            double mixed = (body + crack + snap) * gain;
            WriteSample(buffer, i, mixed);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildHitMarker(int sampleRate)
    {
        float duration = 0.045f;
        int sampleCount = (int)(sampleRate * duration);
        byte[] buffer = new byte[sampleCount * 2];
        double phase = 0.0;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            double freq = 2200.0 - (t / duration) * 950.0;
            phase += 2.0 * Math.PI * freq / sampleRate;
            double env = Math.Exp(-t * 75.0);
            WriteSample(buffer, i, Math.Sin(phase) * env * 0.65);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildReloadSound(int sampleRate)
    {
        float duration = 0.42f;
        int sampleCount = (int)(sampleRate * duration);
        byte[] buffer = new byte[sampleCount * 2];
        Random rng = new Random(7);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            double sample = 0.0;

            // Click 1: Magazine release (0.03s - 0.09s)
            if (t >= 0.03f && t <= 0.09f)
            {
                float lt = t - 0.03f;
                double noise = rng.NextDouble() * 2.0 - 1.0;
                sample += (Math.Sin(2.0 * Math.PI * 680.0 * lt) * 0.5 + noise * 0.5) * Math.Exp(-lt * 65.0);
            }

            // Click 2: Bolt rack & lock (0.25s - 0.36s)
            if (t >= 0.25f && t <= 0.36f)
            {
                float lt = t - 0.25f;
                double noise = rng.NextDouble() * 2.0 - 1.0;
                sample += (Math.Sin(2.0 * Math.PI * 980.0 * lt) * 0.6 + noise * 0.4) * Math.Exp(-lt * 55.0);
            }

            WriteSample(buffer, i, sample * 0.6);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildEmptyClick(int sampleRate)
    {
        float duration = 0.035f;
        int sampleCount = (int)(sampleRate * duration);
        byte[] buffer = new byte[sampleCount * 2];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            double sample = Math.Sin(2.0 * Math.PI * 1150.0 * t) * Math.Exp(-t * 110.0) * 0.5;
            WriteSample(buffer, i, sample);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect BuildPickupChime(int sampleRate)
    {
        float duration = 0.28f;
        int sampleCount = (int)(sampleRate * duration);
        byte[] buffer = new byte[sampleCount * 2];
        double phase = 0.0;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            double freq = (t < 0.12f) ? 587.33 : 880.0; // D5 -> A5
            phase += 2.0 * Math.PI * freq / sampleRate;
            double env = Math.Exp(-t * 9.0);
            WriteSample(buffer, i, Math.Sin(phase) * env * 0.5);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static void WriteSample(byte[] buffer, int index, double value)
    {
        short clamped = (short)Math.Clamp(value * short.MaxValue, short.MinValue, short.MaxValue);
        buffer[index * 2] = (byte)(clamped & 0xFF);
        buffer[index * 2 + 1] = (byte)((clamped >> 8) & 0xFF);
    }

    public void Dispose()
    {
        playerShot?.Dispose();
        enemyShot?.Dispose();
        hitMarker?.Dispose();
        reloadSound?.Dispose();
        emptyClick?.Dispose();
        pickupChime?.Dispose();
    }
}