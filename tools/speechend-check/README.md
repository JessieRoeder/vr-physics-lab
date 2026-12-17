# Checking SpeechEnd outside Unity

`unity-project/Assets/ClaudeLab/Scripts/SpeechEnd.cs` decides whether a *Hold to talk* recording ended mid-word (the *Cut off? Keep holding until you finish.* hint). It has no Unity types, so it can be checked and retuned with plain .NET. This is how its thresholds were chosen.

1. **Make test clips** (needs Python with numpy and scipy). Put a few spoken lab questions in `clips/raw1.wav`, `raw2.wav`… (espeak-ng works, real voices are better), then run `python make_cases.py`. It writes `cases/`: each clip with 60–400 ms of silence after it (should **not** be flagged), the same clips cut at random points (`cut…` = cut while a word was loud, which should be flagged), plus silence and noise.
2. **Run the check** (needs the .NET 8 SDK): `dotnet run -- cases` in this folder. The `.csproj` compiles `SpeechEnd.cs` straight from the Unity project, so it always tests the current code.

It prints how many of each kind were flagged, and exits non-zero if any whole recording was flagged or fewer than 85% of mid-word cuts were caught. Results on 6 espeak-ng sentences at three noise levels (2026-12-12): 0 false alarms out of 75, 90 of 97 cuts caught. Changing either threshold or the "every tail frame" rule makes it fail.

**If the hint fires falsely on a Quest:** record a few questions on the headset's microphone (whole ones, and some let go early), put them in `clips/`, and rerun. Adjust the thresholds in `SpeechEnd.cs` until whole recordings pass again, then check in Play mode.

`clips/`, `cases/`, `bin/` and `obj/` are gitignored: recordings stay on the computer that made them.
