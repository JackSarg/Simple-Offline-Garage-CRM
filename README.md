# Simple Offline Garage CRM

A Windows desktop CRM for independent garages. Manage customers and vehicles, create professional invoices, and keep everything on the local computer—no cloud account required.

## Features

- Customer and vehicle records, including MOT and service details
- Invoice builder with labour, parts, VAT, payment status, and printable PDF output
- Reusable invoice templates for common work
- Dashboard for recent and outstanding invoices
- Configurable garage branding, invoice header, logo, and payment details
- Local data export and import for backup or moving to another computer
- Offline-first SQLite storage; customer data stays on the device

## Requirements

- Windows 10 or later (64-bit)
- No separate runtime is needed when using the packaged release

## Install and run

1. Download the latest `SimpleOfflineGarageCRM-*-Offline-win-x64.zip` release.
2. Extract the ZIP to a folder of your choice.
3. Run `SimpleOfflineGarageCRM.exe`.
4. Complete the Quick Start screen to set up your garage and invoice details.

The application stores its database and settings in `%AppData%\SimpleOfflineGarageCRM`. Generated invoice PDFs are stored in the archive folder configured in Settings.

## Build from source

This solution targets .NET 8 and uses WPF.

```powershell
dotnet build SimpleOfflineGarageCRM.sln -c Release
dotnet test SimpleOfflineGarageCRM.sln -c Release
```

To create a self-contained Windows release:

```powershell
.\installer\build-offline-release.ps1
```

The build script writes a portable release to `artifacts\offline-win-x64` and a versioned ZIP to `artifacts`.

## Data and privacy

The CRM is designed to operate offline. It does not require an account or send customer data to a hosted service. Use the export feature regularly to keep a backup of customer, vehicle, and invoice data.
