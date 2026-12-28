# Privacy note

Tesselware Update Radar 0.3.0 runs locally on Windows. The app does not send telemetry, create an account, upload application lists or store credentials.

The read-only scan starts the local `winget.exe` command and receives its output. A confirmed install starts a separate local WinGet upgrade process. WinGet may contact its configured package sources according to the user's Windows configuration. The app does not request administrator privileges itself.

The app stores profiles, scan history, install history and pre-install snapshots in the user's local application data folder. Any remote diagnostics or telemetry would require a separate documented setting and a new privacy review.


