# Dev log

One entry per working session, oldest first, adapted from the project plan's dev log. Each entry records what was built, where Claude Code (and, early on, a separate planning chat with Claude) helped, where I stepped in, and what broke.

PR numbers refer to the original private development repository; this public copy starts from a single commit.

## Nov 11, 2026 (planning)

**What I built:** Picked the project: a VR physics lab with a Claude-powered assistant that sets up experiments through tool use. Planned the architecture (Unity client runs the tool loop, a thin proxy holds the API key, an 8-round cap) and the Week 1 sessions. Created the project plan and a first version of vr-lab-proxy. Updated session 5 for the Quest 3.

**Where Claude helped:** Proposed the project and the four starting tools, sketched the architecture and Week 1, and wrote the plan. Wrote the proxy and ran it with a dummy key: /health worked, requests without the token were refused, and Claude API errors came back to Unity. Explained API billing (Claude Code on the plan, the proxy on prepaid credits) and gave an MCP explainer for the stretch goal.

**Where I stepped in:** Asked for one project that covers several requirements instead of small demos. Chose the Quest 3 as the target headset. Asked whether the Claude for Teachers plan includes API credits and read the docs myself; we both landed on "probably not."

**What broke:** Nothing yet. The proxy couldn't be tested with a real key until session 1.

## Nov 17, 2026 (at school)

**What I built:** Created the GitHub repo and Unity project from the VR template, with packages and the XR Interaction Simulator. Built vr-lab-proxy: a FastAPI server that holds the API key and forwards /chat behind a shared token. Built the Unity client: ClaudeAgent runs the tool loop through the proxy, with spawn_object (ball, block, pendulum, ramp) and clear_lab, a T-key test prompt, and a Claude Lab menu that sets up the scene. Allowed plain HTTP so the editor and headset can reach the proxy. Wrote PROGRESS.md for picking up on another computer.

**Where Claude Code helped:** The planning chat wrote the proxy (shared as a zip); Claude Code wrote the Unity agent loop, tool classes and setup menu. The planning chat also recommended starting from Unity's VR template for its XR plugins and device simulator, plus Newtonsoft Json. It walked through each setup error (nested folder, PyYAML build, the 401 key check). Claude Code tested the proxy end to end: /health, /chat, a wrong token refused with 401, and a two-round spawn_object tool exchange. Wrote down what isn't in git and how to recreate it. It also worked out where things stood from the files, since there were no notes yet. Compile-checked the scripts in Unity's batch mode (0 errors) before Unity was opened. Fixed two bugs before testing: clear_lab miscounting when Claude clears and spawns in one reply, and the pendulum string script needing its own file. Checked that the keys and Python environments stayed out of the first commit.

**Where I stepped in:** Created the API key (picked "Somewhere else" over the ant CLI sign-in so the proxy could use a key) and bought a small amount of credit. Ran the proxy setup in PowerShell and reported each error back to the planning chat until /chat answered. In Claude Code: chose to test /chat before building the Unity client, opened the project through Unity Hub, ran the first Play-mode test (no errors), and pushed from GitHub Desktop.

**What broke:** pip couldn't find requirements.txt: Windows' Extract All had nested the folder. PyYAML failed to build: the planning chat's requirements used uvicorn[standard], which pulls it in; switched to plain uvicorn. It also left .venv/ out of .gitignore. /chat returned 401 "invalid x-api-key" until the key the proxy loaded was checked against the Console. The XR simulator could grab the T test key, and only the ball and block were tested in Play mode. Claude Code wasn't allowed to stop its leftover test proxy, and its first commit failed because the message was passed as a file path. Git isn't on PATH on the school computer, so Claude Code used GitHub Desktop's copy.

## Nov 17, 2026 (second laptop)

**What I built:** Moved to a second laptop. In-headset prompt panel (preset buttons, reply box, timer, Release button, grab bar to move it). New tools: measure_object, lab_timer, set_gravity, release_objects. Proxy auto-discovery on the Wi-Fi. First Quest 3S build. PRs #1 and #2.

**Where Claude Code helped:** Wrote the panel, tools and discovery code. Caught the keys file saved as env instead of .env, which git would have committed. Found the scene's broken link to the proxy settings. Diagnosed purple objects (no URP material in builds) and the hidden cube (spawn order). Signed the discovery broadcasts so a student device can't pose as the proxy. Before the session, the planning chat listed what to set up on the laptop and checked what was there: Git and Unity Hub with only 2022.3 editors, and no Python in the usual places.

**Where I stepped in:** Installed Unity 6000.3.28f1 and tested every change in Play mode and on the Quest. Noticed Claude's "release when ready" didn't match objects dropping instantly, and chose a Release button over rewording. Added the Windows firewall rule. Questioned the planning chat's advice to install Claude Code, since it seemed to be part of the desktop app already; it was. Swapped the port that the USB cable was plugged into.

**What broke:** Spawned objects were error-purple on the Quest. The panel hid the spawn area. T was both the test-prompt key and the simulator trigger. Windows didn't detect the headset until the cable was put into another port on the same computer. The firewall blocked the headset because Windows marked the Wi-Fi as Public. The planning chat first said Claude Code needed a separate install on the laptop; it's the Code tab in the desktop app.

## Nov 17, 2026 (evening)

**What I built:** Finished Week 1. Session 4: get_scene_state and set_property (mass, height, velocity, friction, bounciness), plus a Heavier + higher preset. Session 2: a typed-input box on the panel, desktop only. Updated the plan's tool table to the eight built tools. Session 4 tested on the Quest 3S; PR #3 merged. The typed input missed PR #3 (pushed minutes after the merge) and went into PR #4 with handoff notes (CLAUDE.md, PROGRESS.md).

**Where Claude Code helped:** Wrote both tools and checked Claude's call chains through the proxy before Unity: "twice as heavy, drop it from higher" became get_scene_state, then mass 2, then height 3. Found the XR simulator would read typed letters as controls and paused the keyboard instead of the simulator, which would have reset the head pose.

**Where I stepped in:** Chose a typed box over just rewording session 2, so the workshop keeps its simplest first step. Tested in Play mode and on the Quest before merging.

**What broke:** A temporary preset edit got saved and committed with the session 4 work; Claude said it hadn't been, then corrected that and restored it in a follow-up commit. PR #3 was merged before the typed-input commit landed, and Claude reported all the code as merged until it checked main.

## Nov 18, 2026 (at school)

**What I built:** Got the classroom network working. The school network blocks the Claude API, so the proxy computer routes API traffic through a locked-down cloud exit node: a $4/month DigitalOcean server, reached at first through Tailscale. The Quest 3S found the proxy by itself and the panel answered. Added the firewall rule on the school computer. Documented the setup in the proxy README and PROGRESS.md (PRs #5 and #6). Fixed the proxy settings link for good: the settings load from Resources by name, so switching computers no longer breaks the scene (PR #7, tested in Play mode). Locked down the exit node: Tailscale SSH only, a DigitalOcean firewall with no inbound rules, and OpenSSH turned off.

**Where Claude Code helped:** Explained that only the proxy computer needs the exit node, compared exit-node options, and wrote the setup with commands checked against Tailscale's docs. Ran checks between each step: exit node active and direct, Anthropic reachable, proxy answering at each new address. Read the proxy log to show the headset's requests never arrived; it had fallen back to localhost. Also reconciled the Nov 17 entries with this computer's session and the planning chat.

**Where I stepped in:** Chose a cloud server over leaving an old laptop on. Created and paid for the droplet, ran its setup in the Web Console, and approved the exit node. Added the firewall rule in admin PowerShell, built to the Quest 3S and tested it. Corrected Claude's button name (Web Console, not Access → Launch Droplet Console) and published the branches from GitHub Desktop. Ran each lockdown step on the server and in the Tailscale and DigitalOcean consoles, and pointed out that turning off the exit node to test would cut off Claude Code too.

**What broke:** The scene lost its proxy settings link again after switching computers. tailscale set --advertise-exit-node didn't stick when run before signing in. Claude Code couldn't push or open PRs, since only GitHub Desktop has the GitHub sign-in on this computer. Tailscale SSH first fell through to a password prompt until the setting took effect. Claude's first firewall test was misleading: with the exit node on, traffic to the server's public address goes through the tunnel and skips DigitalOcean's firewall. Tailscale's console layout didn't match Claude's directions.

## Nov 18, 2026 (laptop)

**What I built:** Measurement graphs, the first Weeks 2–3 item: start_measurement records height, speed, vertical velocity or energy over 1–20 s and draws it live on the panel; read_measurement gives Claude the numbers to explain it. New presets Energy graph and Explain the graph. Replies with Markdown now show as formatted text. Tested in Play mode and on the Quest 3S (PR #11). Also added the --no-track branch rule to CLAUDE.md (PR #10) and confirmed the proxy settings move to Resources worked on the laptop.

**Where Claude Code helped:** Noticed the laptop's main was 11 commits behind before trusting CLAUDE.md and PROGRESS.md, and pulled first. Started recording at Release so t = 0 is the drop, despite the delay before Claude's reply. Checked Claude's calls and its explanation through the proxy before Unity was open, caught Markdown asterisks in the explanation, and tested the fix with .NET regex in PowerShell.

**Where I stepped in:** Asked for branches with --no-track so GitHub Desktop publishes them as new branches. Opened Unity, added the tools, and tested in Play mode and on the Quest. Published the branches and merged.

**What broke:** Claude's reply explaining the graph used Markdown, which the panel would have shown as raw asterisks. Claude's simulation script broke twice on Windows line endings before it ran.

## Nov 18, 2026 (laptop, later)

**What I built:** Voice input, the second Weeks 2–3 item: a Hold to talk button on the panel, and a /transcribe endpoint that runs Whisper (faster-whisper, base.en) on the proxy computer, so recordings never leave it. Also a scrolling reply box for long answers and an Exit lab button that needs two presses. Rebuilt the proxy's environment on Python 3.13. Tested in Play mode and on the Quest 3S (PR #12).

**Where Claude Code helped:** Laid out where speech-to-text could run, with the privacy trade-off, before writing code. Found that the Whisper package's PyAV dependency has no Python 3.15 build and checked which pieces did install. Tested /transcribe without a microphone, using a Windows text-to-speech recording: transcribed exactly in about 0.5 s. Caught that moving the reply into a scroll view would have pushed the graph, voice and text rows to the bottom of the panel.

**Where I stepped in:** Chose to keep students' voices on the classroom computer rather than send them to a cloud service. Stopped the old proxy running in another window so its environment could be rebuilt. Asked for the scrolling reply box and the Exit button after testing, and tested voice on the Quest, including the microphone permission prompt.

**What broke:** faster-whisper wouldn't run on Python 3.15 (PyAV), so Python 3.13 was installed. The first model download failed: Hugging Face's Xet transfer kept dropping the connection on Windows; plain HTTPS downloads fixed it. Long replies spilled out of the reply box until it could scroll.

## Nov 18, 2026 (laptop, evening)

**What I built:** Classroom readiness for the student trial: prompt caching in the proxy, more patient rate-limit retries with a "Claude is busy" message on the panel, and an optional log of students' questions and Claude's answers (text only, off by default). PR #13.

**Where Claude Code helped:** Measured before changing anything: read the account's limits from the API's response headers (1,000 requests, 500,000 input and 80,000 output tokens per minute) and found a lab request is about 2,900 tokens, mostly tool descriptions, so a class without caching would pass the input limit. Checked that cached tokens don't count toward it. Simulated 12 students asking at once: all answered, median wait 7.4 s, none rate-limited, about $0.004 per question.

**Where I stepped in:** Chose classroom readiness as the next step. Approved spending API credit on the burst test and sized it to the real class (a class of 19, so 12 rather than 36). Re-tested the lab in Play mode with the new proxy.

**What broke:** Release stopped responding once in Play mode, then worked again without changes; not reproduced. Suspected cause: the typed-input box keeping focus, which pauses the keyboard the XR simulator's trigger key uses.

## Nov 18, 2026 (laptop, night)

**What I built:** The stretch item: a Unity MCP server, so Claude Code can drive the open Unity Editor. It lists GameObjects, reads and changes components, enters and leaves Play mode, reads the Console, and asks the lab a question and presses Release like a student (PR #14). Renamed the Unity project folder from claude-code-intro to unity-project, so it no longer shares the repo's name (PR #15). Tested on the Quest 3S.

**Where Claude Code helped:** Wrote the server and an Editor-only bridge with a per-Editor token. Ran a ball drop through it before Claude Code could load it. Found why a session couldn't connect (it started in the inner folder) and made the config work from either folder. Did the rename with git mv so history follows, checked the local Library and token files moved with it, and ran a 3 m ball drop end to end from Claude Code. Opened the two PRs, the second stacked on the first.

**Where I stepped in:** Asked whether the two folders were needed at all, which led to the rename. Closed Unity and re-added the project in Unity Hub. Ran Play mode by hand, which showed the unsaved-scene marker followed Claude's commands, and checked Undo History (Window → General → Undo History, not Edit as Claude said). Chose two PRs, retargeted the second to main, merged both, and tested the build on the Quest.

**What broke:** The server failed with "Connection closed" from the inner folder. The rename failed with "Permission denied" until an idle Claude Code session using that folder was archived. Claude's first bridge change never entered Play mode while Unity was in the background. Claude blamed the bridge for the scene showing unsaved changes after Play mode; Undo History showed Unity's UI layout (Driving RectTransform), and it still happens on some runs.

## Nov 18, 2026 (laptop, late night)

**What I built:** Drafted the 90-minute workshop, "Building a tool-using agent in Unity". The lab guide has participants write a paint_object tool, then strip clues from its description to see what Claude relies on. The instructor notes cover setup a week before, a run of show, problems we hit, and likely questions. Added the finished tool as workshop/PaintObjectTool.cs (PR #16) and tested it in Play mode. Brought PROGRESS.md up to date for the MCP server, the folder rename and the workshop (PR #17), and cleared out every merged branch. Prepared the student trial: a printable observation sheet and a checklist for the school computer. Added school prep notes to CLAUDE.md and PROGRESS.md (PR #18), so a Claude Code session at school starts with what this one knew.

**Where Claude Code helped:** Read the lab's code to pick a tool participants can write in 25 minutes, wrote it, and compiled it against the project with Unity's own compiler outside the project. Drew the tool-loop diagram. Had a separate agent check the lab guide and instructor notes against the code: it found 11 problems, including blue paint on an already-blue block, a wrong token that shows up as a connection failure, and a break-the-description test that wouldn't break. All were fixed. Kept the answer file outside unity-project so it can't clash with participants' own copies. Built the trial checklist from the proxy README's per-class steps plus the Nov 18 changes the school computer hadn't pulled yet: the folder rename, Python 3.13 for voice input, and a fresh headset build.

**Where I stepped in:** Picked the workshop as the next step and left Claude to draft it during dinner. Asked for the answer file in the repo. Added the tool to the assistant and tested three requests in Play mode: red, everything green, and pink, where Claude offered red or purple instead of guessing. Merged PRs #16 and #17, and chose to delete the old merged branches. Asked for the observation sheet and school checklist.

**What broke:** Nothing broke in Unity. Some of Claude's doc edits picked up stray bold formatting and needed a second pass. Claude painted by type without calling get_scene_state first, though the description suggests it. The workshop hasn't had a dry run yet.

## Nov 19, 2026 (at school)

**What I built:** Got the school computer ready for the student trial after its repo folder was cloned fresh: restored .env, installed Python 3.13, rebuilt both Python environments, downloaded the voice model, opened unity-project and built for the Quest. Replaced the Tailscale exit node with a NetBird exit node on the same server, after Tailscale stopped getting traffic through. One Quest 3S on the classroom network asked two spoken questions and got answers. Docs PR for the NetBird setup (PR #19). Installed the new build on all 9 class headsets. Tested the question log and fixed a bug that kept LOG_QUESTIONS in .env from working (PR #20). Gave Whisper a hint of the lab's vocabulary after a headset test misheard two words; on 48 spoken test clips exact transcriptions went from 38 to 46 (PR #21). Each question now carries a snapshot of the lab, after Claude twice told me the balls were still waiting when I'd already pressed Release (PR #22, tested in Play mode). Rebuilt and reinstalled every class headset with both fixes.

**Where Claude Code helped:** Checked each item on the trial checklist instead of asking, and found the repo folder had been deleted and recloned; copied just .env out of the Recycle Bin. Ran an end-to-end Play-mode test through the Unity MCP tools. Since Claude Code loses its connection on the classroom network without a working tunnel, left a script that waited for the network switch and recorded routes, DNS, tunnel state and web access; that showed Tailscale reaching the server but getting almost nothing back. Read NetBird's docs (exit nodes, relay over HTTPS 443) and wrote the setup, then confirmed the headset's requests in the proxy log.

**Where I stepped in:** Approved restoring .env from the Recycle Bin and installing Python 3.13. Opened the project in Unity, made the settings file and built. Did each network switch while the recorder ran. Created the NetBird account and setup key, rebooted the server for updates instead of running the Ubuntu release upgrade, and tested the headset with voice.

**What broke:** The fresh clone lost every untracked file (.env, .venv, Library, settings asset). Only Python 3.15 was installed, which voice input can't use. Tailscale had worked the day before but now got no data back through the tunnel and no answer from its relays. Turning the exit node off to test would have cut off Claude Code too. The Unity MCP server failed to connect at session start because its environment didn't exist yet. The question log never turned on from .env: main.py imported questionlog and speech before loading .env, so LOG_QUESTIONS, WHISPER and WHISPER_MODEL there were ignored. Lab Claude described the lab from memory: Release isn't reported to it, and its instructions lived in each computer's gitignored settings file. During the reinstall, the USB connection dropped on five headsets; two had actually finished, and replugging fixed the rest.

## Nov 19, 2026 (laptop, home)

**What I built:** Brought the home laptop up to date with the day's school work (PRs #19–#23). Restarted the proxy so it has the .env fix and the Whisper hint. Built and installed the lab-snapshot build on the 10th (home) Quest 3S, so every headset now has it. The home headset answered a spoken question through the laptop's proxy. Marked the laptop steps done in PROGRESS.md so the next session starts at the student trial (PR #24), and deleted the day's merged branches.

**Where Claude Code helped:** Followed the handoff steps the school session left in PROGRESS.md, and checked main was already current before trusting them. Compared the laptop's proxy token with the school's by fingerprint only, so no token was shown or copied and either computer works with any headset. Checked the compile and ran a Play-mode ball drop through the Unity MCP tools: Claude spawned a ball at 2 m from the instructions now in the code, asked for a prediction, and the ball fell on Release.

**Where I stepped in:** Opened unity-project, let it recompile, and built and installed to the home headset. Asked for the proxy to be started, then tested a spoken question on the home headset. Merged PR #24 and chose to delete the merged branches.

**What broke:** Nothing. The scene showed unsaved changes after Play mode again (Driving RectTransform), and the build added PerformanceTest files under Assets/Resources, which stay out of commits.

## Nov 20, 2026 (at school)

**What I built:** Fixed NetBird's exit node, which had stopped working on every network, the hotspot included. Added a watchdog on the server that restarts NetBird if it loses its connection to NetBird's service for 3 minutes. Turned off NetBird login expiration for the school computer and deleted its stale duplicate. Watchdog and docs in PR #25. Then tested on the classroom network with NetBird and a headset: a spoken "spawn a cube a meter above the ground" was set up, Release dropped it, and the next question carried a snapshot showing it resting on the floor. A first student try-out (5 questions) showed "roll a ball down a ramp" putting the ball beside the ramp, so spawn_object can now place a ball or block at the top of a ramp, and refuses ramps that would run into a wall (tested in Play mode, PR #27). Cleared the VR template's demo objects, UI, room and teleport setup out of the scene, and added a Build Lab Room menu item that builds an 8.5 × 6 m room with 3 m walls lined up with the lab; a 2 m ramp now fits and the ball stops at the back wall (PR #28). The ramp worked in a headset with the new build; it's on 3 of 9 headsets so far. Saved the USB installer as tools/install-headsets.ps1.

**Where Claude Code helped:** Read NetBird's events, which showed the tunnel connecting and then losing the server about 30 s later, so the server end was the problem, not the network. Spotted that Tailscale signing back in had re-selected the exit node and cut the internet. Walked through checks in DigitalOcean's Recovery Console (memory, out-of-memory kills, services, the server's internet) that found its NetBird disconnected from NetBird's service. Checked NetBird's status page, ran a 10-minute tunnel monitor, then wrote, installed and dry-run tested the watchdog over Tailscale SSH.

**Where I stepped in:** Ruled out the classroom network by trying the hotspot. Found the Recovery Console under the droplet's Settings tab when Claude's directions didn't match DigitalOcean's layout. Ran the commands in the console and restarted NetBird there. Made the NetBird dashboard changes and restarted Tailscale with no exit node.

**What broke:** The server's NetBird dropped its management connection ("error reading from server: EOF") and never reconnected, so every client lost the exit node. The school computer's NetBird sign-in had lapsed and it came back as a duplicate peer. Tailscale, on signing back in, routed everything to the unreachable server. Claude couldn't reach the server until Tailscale was signed in again, and its directions to the Recovery Console were wrong. The first ramp fix still failed: a 2 m ramp went through the room's front wall, which pushed the ball off sideways; a temporary collision log found it. Twice, pressing Play straight after a recompile started a broken Play session (thousands of template UI errors, blank proxy address); restarting Play mode cleared it. Balls rolled away forever until the new room's walls. Claude sized the room's front wall 0.1 m too short for a 2 m ramp at first, and listed tooltip objects to delete that only exist in Play mode. Headset installs kept failing as headsets connected (likely sleeping headsets dropping USB), and in the last round the installer never saw a headset at all, so 6 headsets still need the new build.

## Nov 20, 2026 (laptop, home)

**What I built:** Brought the laptop up to date with the day's school work (PRs #25–#29): the lab room, ramp spawning and the headset installer. Built and installed the new build on the home headset, which now has the ramp fix and the room and works. Marked the laptop steps done in PROGRESS.md (PR #30). Deleted the merged branches and a never-merged revert branch, so GitHub had only main. Added tools/wifi/switch-wifi.cmd, a double-click script that moves a Windows class laptop onto one Wi-Fi network from a profile exported to a USB stick, so the laptops don't have to be switched by hand (PR #31).

**Where Claude Code helped:** Read the school handoff, the merged PRs and the day's dev log entry, and summarized the day. Found that the laptop's leftover scene change (two default fields Unity had added) would block pulling the rebuilt scene, and discarded only that file. Checked the compile and the new hierarchy, then repeated the student's request in Play mode: "Roll a ball down a ramp" fit a 2 m, 25° ramp first time, and after Release the ball rolled down and stopped against the back wall, as it did at school. Kept the Wi-Fi password out of the script and the repo by reading it from the exported file, and saved the network for the signed-in user so no administrator rights are needed. Tested the script's check mode and error cases, and its reading of a real Windows export (made without the password, then deleted), without adding a network to the laptop. The real switch hasn't been tried on a class laptop.

**Where I stepped in:** Approved discarding the scene change and pulling. Opened Unity, built and installed to the home headset, and tested it there. Merged PR #30, asked what the revert branch was, and chose to delete it. Asked for a way to switch the class laptops' Wi-Fi without doing each by hand, and said they were Windows laptops.

**What broke:** Nothing. Play mode started clean, without the error flood seen at school, and opening Unity didn't re-save any template files on this laptop.

## Demo laptop on a phone hotspot

**What I built:** Set up a second laptop to run the proxy for a demo on a phone hotspot: Python 3.13, the proxy's packages, the .env and the Whisper model, all without admin rights. A headset found the proxy by itself and got an answer to a question. Demoed the lab to a group of teachers, to a good response. Recorded the setup in PROGRESS.md.

**Where Claude Code helped:** Read CLAUDE.md and PROGRESS.md and listed what the laptop was missing. Installed Python for the user only with winget, and checked the .env's token by its fingerprint without showing either value. Tested /health, /chat and a wrong token. Found the headset had no IPv4 address on the hotspot and gave it a fixed one. Wrongly blamed the laptop's security software's firewall at first, until the proxy's log showed the headset had already got through.

**Where I stepped in:** Approved the Python install and kept voice on. Pasted the API key and token into the .env in Notepad, and added the firewall rule from an admin PowerShell. Noticed the headset had switched to another Wi-Fi, set its fixed IP address, and tested from the headset.

**What broke:** The hotspot gave the headset only an IPv6 address, which the lab app can't use; a fixed IPv4 address in the hotspot's range fixed it. The first browser test after that failed and a later one worked.

## Whisper hint after the demo

**What I built:** Before the demo, checked that the headset going along had the latest build. Afterwards, brought the demo laptop's notes into the main computer's copy, and changed the Whisper vocabulary hint from what the demo showed: "Gravity on the Moon" became "Let's drop stuff on the Moon", because a teacher's "let's drop stuff on the Moon" was heard as "scrap stuff" (PR #35).

**Where Claude Code helped:** Compared the headset's app install time with the build's over adb. Noticed "drop" was already in the hint, but not the way people said it, so used the teacher's phrase. Made 12 new "drop" clips with Windows voices and compared the old and new hints on all 36 clips, with and without noise: both got 69 of 72 exactly right, missing the same 3 small words. Said plainly that the real mishearing wasn't reproduced, so the fix is untested. Kept Unity's settings churn out of the commit. When the pull request button didn't appear after publishing, checked the branch was on GitHub and pointed to Branch → Create pull request.

**Where I stepped in:** Asked whether the headset was ready for the demo, asked for the demo laptop's updates, chose the hint change from the demo's findings, approved the commit, published the branch, and opened and merged the PR.

**What broke:** Nothing in the code. The synthetic voices never made the "scrap" mistake, so the fix still needs a spoken test in a headset after a proxy restart. GitHub Desktop didn't show its usual Create Pull Request button after publishing.

## Dec 3, 2026 (at school)

**What I built:** Tests for the proxy: 25 offline checks that fake Claude, so they need no network or API credit, and a live check script for a running proxy (PR #36). Made the workshop's lab guide and instructor notes in `workshop/` the only copy, including a fix to Challenge 1 that had first been made in this public repo. Set up a repeatable way to keep this public copy in step with the development repo: shared files written so they can be public, private details kept in two files that are never published, and a publish script that scans everything against a deny list before making a branch here (PRs #37, #38). Published to this repo for the first time with it (PR #1 here).

**Where Claude Code helped:** Wrote the tests, then checked they catch a real bug: with the token check removed from a copy of the proxy, 3 of them failed. Compared the development repo with this one file by file and found the one real fix among the wording changes made for the public copy. Checked the workshop guide's old copy against the markdown before making the markdown the only source. Built the publish script so it only ever exports committed files and never sends the development repo's history, then tested it with a planted leak (blocked) and in both Windows PowerShell 5.1 and PowerShell 7. Suggested rewording CLAUDE.md so its lines about the private side read correctly in this copy too.

**Where I stepped in:** Remembered that this repo had a fix the development repo didn't, and pointed Claude Code to it. Spotted that the deny list's API-key pattern would also flag the placeholder in `.env.example`, just as the first dry run stopped on that line; the pattern now matches only a real key's length. Decided that the workshop markdown should be the one source, and that mentioning the private side in CLAUDE.md is fine. Pasted the original planning chat so the Nov 17 entry could say whether the planning chat or Claude Code did each thing. Published the branches and merged the PRs in GitHub Desktop.

**What broke:** The tests first failed to import: this computer's `anthropic` library is version 2.10, which uses `httpx2` instead of `httpx`, and the tests now handle both. The publish script's first run treated a one-line git result as a string and took its first character instead of the line. Claude Code deleted a local branch before checking its PR had merged; the commit was safe on GitHub. Twice a PR wasn't yet open or merged when reported, and checking GitHub caught both before anything depended on it.

## Dec 11–15, 2026 (written while traveling, applied on the laptop)

**What I built:** Five items from the list of next steps: empty *Hold to talk* recordings now go in the question log, with `summarize_log.py` to count a day's questions, answer rounds and empty recordings per headset; a *What can you do?* preset button; a chime and flash on Release so people look the right way; a panel that comes back to you (X on the left controller, B in the Editor, or by itself when you walk more than 3 m away); and reminders to keep holding *Hold to talk*, with a hint when a recording sounds cut off. Tested in Play mode and with the live proxy.

**Where Claude helped:** A Claude.ai session wrote all five from this public copy while I was traveling and delivered them as patch files, so the development repo stayed the source. It wrote six offline proxy tests and checked that one fails if the logging call is removed. It tuned the cut-off detector outside Unity on synthetic speech: no false alarms on 75 recordings ending in silence, and 90 of 97 mid-word cuts caught; that check harness is now in `tools/speechend-check/`. It generated the chime in code, so there's no audio asset. Back on the laptop, it found the laptop's copy of the development repo was three weeks behind, and compared the untracked files blocking the pull with git history before saying they could go. Claude Code applied the patches with `git am --3way` (all clean) and ran the 31 offline tests.

**Where I stepped in:** Chose the items and the patch-file route. Worked out which local folder was the development repo. Pulled, moved the old files aside, and had Claude Code apply the patches. Published the branches, ran the proxy with question logging on for an empty recording and a spoken question, tested all three Unity changes in Play mode, and committed the meta file Unity made for the new script. Asked how a student agrees to Claude's suggestion on a headset, which showed there's no way without speaking; a *Yes, do that* button is now on the list of ideas.

**What broke:** Nothing in the code at this stage. The pull was blocked by untracked older copies of the two workshop guides. The proxy wouldn't start with plain `python`, which found a system Python without the proxy's packages; `.venv\Scripts\python` worked. The new script's meta file was missed at first, since Unity only makes it when the project is opened.

## Dec 16, 2026 (laptop and a Quest)

**What I built:** Tested the Dec 11–15 changes on a Quest: the Release chime and flash, X bringing the panel back, the keep-holding hints (no false cut-off hints) and the *What can you do?* preset all passed. Fixed a panel thrown into the sky that followed you but stayed overhead: it now comes back at reading height (tested on the Quest). Fixed three fall-measurement problems: an object released at 0 m stayed "falling" forever, fall times read about 0.02 s short, and impact speeds read 2–3% low. After the fix, a 2 m drop reads 0.64 s at 6.27 m/s and a 10 m drop 1.43 s at 14.01 m/s, matching the textbook values (tested in Play mode).

**Where Claude helped:** The lab's own Claude, asked during the headset test to look for problems, wrote a full bug report: steps to reproduce, expected and actual results, a correct guess at the cause, and a note that fall times ran short. Claude in a Claude.ai chat, working on the laptop's files, traced it to Unity's first-contact event never firing for an object already touching the floor. It simulated Unity's physics stepping to find why times read short and speeds low, and picked a timing method that matched √(2h/g) within 1 ms from 0.5 to 25 m before writing it. It found the panel's follow check measured only sideways distance. It also noticed the chat was linked to a different computer, which is why folder access kept failing, and kept a Unity Cloud project ID that Unity had written into the project settings out of the commits.

**Where I stepped in:** Built to the Quest and ran every check. Threw the panel into the sky on purpose, which found the height bug. Asked the lab's Claude to check for issues, then dictated its report into the chat. Switched the chat to this laptop. Made the branches, committed only the real changes, and merged the PRs.

**What broke:** Two bugs in code that had passed Play mode: the panel's height and the fall recorder. The X test couldn't be done with the panel in the sky, because auto-follow, the same code, brought it down first. Neither fix could be compiled outside Unity, so Unity's Console was the first check. Left for later: an object released while resting on another object still reads "falling".

## Dec 24–25, 2026 (laptop and a Quest)

**What I built:** A *Yes, do that* button under Claude's reply, so a student on a headset can agree to a suggestion without speaking (PR #50). Ramp runs are now timed from Release to the bottom, and an object released while resting on another reads as resting instead of "falling" (PR #51). A ball and a block can race down one ramp, with friction that matches the textbook, and the *Ramp* button sets that race up (PR #54). Moved the default model from Claude Sonnet 5.5 to 5.6, at the same price per token (PR #52). On a 1 m, 30° ramp the ball takes 1.02 s and reaches 3.48 m/s, and a block with friction 0.2 takes 1.50 s and reaches 2.23 m/s, with the same numbers in Play mode and on a Quest.

**Where Claude Code helped:** Tested each change in Play mode through the Unity MCP tools and compared the results with hand calculations. That showed a rolling ball was too slow, and it traced this to the project's 20 rad/s spin limit. Compared the two models on a short conversation: Sonnet 5.6 cost less per question ($0.0029 against $0.0048) and answered faster (6.8 s against 9.2 s), in a small test outside Unity. Reproduced the block jumping off the ramp before changing anything, then found a second problem behind it: Unity's default friction can hold a flat object up to twice too hard, so the block stuck at the top.

**Where I stepped in:** Clicked the *Yes, do that* button and found it did nothing. Noticed the block jumping off the ramp in the headset, and later that the *Ramp* button led to only a ball. Asked about moving to Sonnet 5.6. Replaced the expired API key. Made the builds, tested on the Quest, and published and merged the PRs.

**What broke:** The Yes button looked for certain phrases in Claude's reply and stayed grey for real offers such as "I'll set it up when you say go"; now it's on unless the last question is one "yes" can't answer. Two objects on one ramp were placed inside each other, and Release threw the block off. The API key had expired, and the panel blamed the lab's own token, because it shows that message for every 401.
