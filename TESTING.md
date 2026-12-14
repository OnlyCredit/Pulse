# Version 1.1.0

On Windows x64, an isolated test build checked the Insights actions for normal memory, high memory, low storage and sustained CPU load. Simulated timer checks covered all three modes and intervals of 5, 15, 30, 60 and 1,440 minutes. Verified the tray indicator state, a sample frame CSV, NVIDIA readings and the fallback with NVIDIA detection disabled. No live cleanup, driver search or internet speed test was run for this version. Hardware support varies. The executable is unsigned.
## Earlier local checks

Tested on one Windows x64 machine. The test harness used disposable files and isolated preferences.

- Verified the review button did not remove a file. Changing the selection reset confirmation. Confirming recycled the selected test file.
- Verified manual and automatic test files in the Windows Recycle Bin. Recently created, changed, locked and non-.tmp files were excluded in the automatic cleanup test.
- Simulated a due weekly scan, with and without recycling. Tested disabled and low-storage conditions. No full weekly interval elapsed during testing.
- Verified settings after restarting the test form, a RAM threshold and cooldown simulation, a working-set trim on the test process, pause, resume, tray restoration and 48 page changes.
- Checked label and button sizing at the local display scale. Other display scales, other Windows versions, external admin tools and game performance remain unverified.

