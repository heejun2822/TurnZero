// Runtime-only output check; the existing listener/mute/volume settings are preserved.
TurnZero.LocalSoundPlayer player = UnityEngine.Object.FindAnyObjectByType<TurnZero.LocalSoundPlayer>();
if (!EditorApplication.isPlaying || player == null)
{
    return new { Started = false };
}

string report = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../output/audio/2026-12-17/native-output.json"));
bool background = Application.runInBackground;
float listenerVolume = AudioListener.volume;
bool listenerPaused = AudioListener.pause;
List<object> results = new List<object>();
System.Collections.IEnumerator Probe()
{
    Application.runInBackground = true;
    // An eval can resume an unfocused editor before its DSP clock resumes.
    yield return null;
    yield return new WaitForSecondsRealtime(0.25f);
    foreach (TurnZero.BattleSoundDefinition sound in player.Library.Sounds)
    {
        player.StopAll();
        float peak = 0;
        double squared = 0;
        int count = 0;
        double dsp = AudioSettings.dspTime;
        bool accepted = player.Play(sound.Id);
        float until = Time.unscaledTime + sound.Clips[0].length + 0.12f;
        while (Time.unscaledTime < until)
        {
            float[] samples = new float[1024];
            AudioListener.GetOutputData(samples, 0);
            foreach (float sample in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(sample));
                squared += sample * sample;
            }

            count += samples.Length;
            yield return null;
        }

        results.Add(new { Id = sound.Id.ToString(), Accepted = accepted, Peak = peak,
            Rms = System.Math.Sqrt(squared / System.Math.Max(1, count)), DspSeconds = AudioSettings.dspTime - dsp });
    }

    player.StopAll();
    Application.runInBackground = background;
    string json = Newtonsoft.Json.JsonConvert.SerializeObject(new
    {
        Complete = true,
        SampleRate = AudioSettings.outputSampleRate,
        ListenerVolumeBefore = listenerVolume,
        ListenerVolumeAfter = AudioListener.volume,
        ListenerPauseBefore = listenerPaused,
        ListenerPauseAfter = AudioListener.pause,
        Voices = player.GetComponentsInChildren<AudioSource>().Length,
        Results = results
    }, Newtonsoft.Json.Formatting.Indented);
    System.IO.File.WriteAllText(report, json);
}

player.StartCoroutine(Probe());
return new { Started = true, Report = report, Sounds = player.Library.Sounds.Length };
