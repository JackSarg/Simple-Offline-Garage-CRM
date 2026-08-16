# Offline Windows release

Run `build-offline-release.ps1` from PowerShell. It creates a self-contained Windows x64 release in `artifacts/offline-win-x64` and a versioned portable ZIP ready to copy to another computer.

Copy the complete output folder to the target Windows 10/11 x64 PC and run `SimpleOfflineGarageCRM.exe`. The target computer does not need internet access or a separate .NET installation.

On first launch, Quick Start collects the garage identity, invoice header, contact details, logo, invoice archive folder, and default MOT price. A fresh local database is created in `%AppData%\SimpleOfflineGarageCRM`; no development or dummy customer data is included.

Application upgrades replace only the program files. The database and settings remain under `%AppData%`, while invoice PDFs remain in the configured archive folder.
