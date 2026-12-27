# Google Contacts To Dymo Address
Dymo Label Software is great for creating mailing labels, but keeping multiple addressbooks up to date is hard. Keep your contacts up to date in Google Contacts, and use this tool to convert them to a Dymo Addressbook suitable for opening in Dymo Label Software v8.5.1. This tool converts Google Contacts CSV files to Dymo Addressbook ABX files.

## Download and run

1. Open the [latest release](https://github.com/jamielaundon/google-contacts-to-dymo-address/releases/latest).
2. Under *Assets*, download `google-contacts-to-dymo-address.v<version>.zip`, for example `google-contacts-to-dymo-address.v1.4.0.zip`.
3. Extract the zip to a folder.
4. Put your exported `google.csv` in the same folder. The [step-by-step guide](#step-by-step-guide) explains how to export it.
5. Double-click `google-contacts-to-dymo-address.exe`. It creates `dymo.abx` in the same folder, ready to import into Dymo Label.

The program runs on 64-bit Windows with nothing else to install.

The program isn't code-signed, so Windows may show a warning the first time you run it. To continue, choose *More info* > *Run anyway*.

## Usage

```
google-contacts-to-dymo-address [input.csv] [output.abx]
```

* `input.csv` is the Google CSV export. If you leave it out, `google.csv` in the current folder is used.
* `output.abx` is the address book to create. If you leave it out, `dymo.abx` is created in the same folder as the input. An existing file is overwritten.

Put quotes around paths that contain spaces. Use `--help` to show the usage. It is also shown if there are too many arguments, or if there are none and `google.csv` isn't found.

Contacts with no address are skipped, with a warning that names each one.

If something goes wrong, the program explains the problem and leaves any existing address book alone. For a CSV file it can't use, it also shows details such as the line, the text or the missing columns. Problems it can work around, such as a stray quote mark, are shown as warnings.

The exit code is 0 for success, 1 if the conversion failed and 2 for incorrect usage.

Both versions of Google's CSV export work:

* Current exports, with the columns `First Name`, `Last Name` and `Address 1 - Formatted`. The name on the label is made from the prefix, first, middle and last names, and suffix.
* Older exports, with the columns `Name`, `Given Name`, `Family Name` and `Address 1 - Formatted`.

Choose *Google CSV* when you export, not *Outlook CSV*. If a contact has several addresses, the first one that is filled in is used.

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build src/google-contacts-to-dymo-address.sln
```

To run it against the sample input (this writes `dymo.abx` to `examples/`):

```
cd examples
dotnet run --project ../src/google-contacts-to-dymo-address
```

To check the output and error messages (needs Bash, such as Git Bash on Windows):

```
tests/check.sh src/google-contacts-to-dymo-address/bin/Debug/net10.0/google-contacts-to-dymo-address
```

To create a standalone Windows program that doesn't need .NET installed:

```
dotnet publish src/google-contacts-to-dymo-address -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

The CSV is read with [CsvHelper](https://joshclose.github.io/CsvHelper/).

See `examples/` for a sample input and the output it produces.

## Builds and releases

GitHub Actions builds every push and pull request on Windows and runs `tests/check.sh`. The standalone program can be downloaded from the *Artifacts* section of each run.

To publish a release, add the new version to the [version history](#version-history), merge it to `main`, then push a version tag:

```
git tag v1.4.0
git push origin v1.4.0
```

The tag sets the program's version, and a zip of the program is attached to the release. Tags with a suffix, such as `v1.4.0-beta.1`, are published as pre-releases.

## Step-by-step guide

* View your contacts at https://contacts.google.com
* Add your contacts to a group, for example *Newsletter*
* Choose *More* > *Export*
* Select the Group you wish to export
* Select Google CSV format, and choose *Export*
* `google.csv` will be downloaded. Place this in the same folder as `google-contacts-to-dymo-address`, ensuring the file is called `google.csv`.
* Run `google-contacts-to-dymo-address`
* Open Dymo Label, and choose *Address Book* > *Import*
* Select the `dymo.abx` that has been generated
* Print your labels

## Version history

### 1.4.0 (26 December 2026)

* Changed the licence from GPL-2.0 to MIT.
* The download now includes the licences of the third-party software it contains.

### 1.3.0 (23 December 2026)

* Added support for Google's current CSV export, which has `First Name` and `Last Name` columns. Older exports still work.
* If a contact's first address is empty, the next one that is filled in is used.
* Contacts with no address are skipped, with a warning.
* Blank lines are no longer added after an address, or in place of a missing name.
* Names in any alphabet are shown correctly in the console.

### 1.2.0 (23 December 2026)

* You can choose the input and output files, and show help with `--help`.
* Problems with the CSV file are explained, with details such as the line and column.
* A failed run no longer damages an existing address book.
* The window stays open after a double-click until you press a key.

### 1.1.0 (23 December 2026)

* Moved from .NET Framework 4.5 to .NET 10. The program is now a single file for 64-bit Windows, with nothing else to install.
* Updated CsvHelper from 2.13.5 to 34.1.0.

### 1.0.1 (29 December 2015)

* First release.

## Licence

[MIT](LICENSE). The download also contains other software, listed in [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) with its licences.
