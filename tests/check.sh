#!/usr/bin/env bash
# Checks the program's output, messages and exit codes.
# Usage: tests/check.sh path/to/google-contacts-to-dymo-address[.exe]
set -u
app=$(realpath "$1")
examples=$(realpath "$(dirname "$0")/../examples")
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cd "$work"
failures=0
header='Name,Given Name,Family Name,Address 1 - Formatted'

# check <description> <expected exit code> <expected text> [arguments...]
check() {
  local name=$1 code=$2 text=$3 actual
  shift 3
  echo "=== $name"
  "$app" "$@" > log 2>&1 < /dev/null
  actual=$?
  tail -n +4 log
  if [[ $actual != "$code" ]]; then echo "FAIL: exit code $actual, expected $code"; ((failures++)); fi
  if ! grep -qF -- "$text" log; then echo "FAIL: expected text: $text"; ((failures++)); fi
  if grep -q 'unexpected' log; then echo "FAIL: unhandled error"; ((failures++)); fi
}

same_as_example() {
  if ! diff --strip-trailing-cr "$examples/dymo.abx.xml" "$1"; then echo "FAIL: $1 is wrong"; ((failures++)); fi
}

check 'no arguments, no google.csv' 2 'Usage:'
check 'help' 0 'Usage:' --help
check 'too many arguments' 2 'at most 2' a b c
check 'blank argument' 2 'blank' ''
check 'file not found' 1 'could not be found' missing.csv
check 'folder not found' 1 'could not be found' nowhere/missing.csv
mkdir folder
check 'folder as input' 1 'is a folder' folder

cp "$examples/google.csv" .
check 'default files' 0 'Exported 3'
same_as_example dymo.abx
mkdir 'my files'; cp google.csv 'my files/contacts.csv'
check 'input only' 0 'Exported 3' 'my files/contacts.csv'
same_as_example 'my files/dymo.abx'
check 'input and output' 0 'Exported 3' google.csv labels.abx
same_as_example labels.abx
check 'new format' 0 'Exported 3' "$examples/google-new-format.csv" new.abx
same_as_example new.abx
{
  echo 'Name Prefix,First Name,Middle Name,Last Name,Name Suffix,Address 1 - Formatted,Address 2 - Formatted,Address 3 - Formatted'
  echo 'Dr,Ann,Bea,Cole,PhD,1 St,2 St,'
  echo ',Dan,,,,, ,3 St'
  echo ',Eve,,Fox,,,,'
} > parts.csv
check 'new format, name parts and later addresses' 0 'Line 4: skipped Eve Fox' parts.csv parts.abx
for text in '<FileAs>Dr Ann Bea Cole PhD</FileAs>' '<FileAs>Dan</FileAs>' '1 St' '3 St'; do
  grep -qF "$text" parts.abx || { echo "FAIL: missing $text"; ((failures++)); }
done
grep -qF '2 St' parts.abx && { echo 'FAIL: used the second address instead of the first'; ((failures++)); }
printf '%s,Address 2 - Formatted\nTom Smith,Tom,Smith,,2 St\n' "$header" > second.csv
check 'old format, second address' 0 'Exported 1' second.csv second.abx

check 'output folder missing' 1 'could not be saved' google.csv nowhere/labels.abx
check 'output is a folder' 1 'could not be saved' google.csv folder
check 'output is the input' 1 'same file' google.csv ./google.csv

: > empty.csv
check 'empty file' 1 'is empty' empty.csv
printf '\n\n' > blank.csv
check 'only blank lines' 1 'only blank lines' blank.csv
echo "$header" > header.csv
check 'headings only' 1 'no contacts' header.csv
printf 'First Name,Last Name,Home Street\nTom,Smith,1 St\n' > outlook.csv
check 'Outlook file' 1 'looks like an Outlook' outlook.csv
echo "${header//,/;}" > semi.csv
check 'semicolons' 1 'semicolons or tabs' semi.csv
printf 'PK\003\004\024\000\006\000junk\n' > excel.csv
check 'Excel file' 1 'looks like an Excel' excel.csv

cp dymo.abx before.abx
printf '%s\nTom Smith,Tom,Smith,1 St\nJane,Jane,Watson,"2 High St\nTown\nBob,Bob,B,3 St\n' "$header" > google.csv
check 'unclosed quote' 1 'line 3'
printf '%s\nTom\vSmith,Tom,Smith,1 St\n' "$header" > google.csv
check 'unsupported character' 1 'U+000B'
cmp before.abx dymo.abx || { echo 'FAIL: a failed run changed dymo.abx'; ((failures++)); }
printf '%s\nTom "T" Smith,Tom,Smith,1 St\nJane Watson,Jane\n🎉 Zoë,Zoë,,東京\n' "$header" > google.csv
check 'stray quote' 0 'Line 2: misplaced quote'
check 'short row' 0 'Line 3: only 2 of 4'
grep -q '🎉 Zoë' dymo.abx || { echo 'FAIL: emoji lost'; ((failures++)); }
check 'no address' 0 'Line 3: skipped Jane Watson'
grep -q 'Jane' dymo.abx && { echo 'FAIL: contact without an address was exported'; ((failures++)); }

printf '%s\nTom,Tom,,"1 St\nTown\n\n"\n,,,"2 St\nTown"\n,,,\n' "$header" > google.csv
check 'untidy addresses' 0 'Exported 2'
check 'blank row' 0 'Line 8: skipped a contact with no name'
tr -d '\r' < dymo.abx | grep -qE '^$|<AddressData>$' && { echo 'FAIL: blank line in an address'; ((failures++)); }
printf '%s\nTom,Tom,,\nJane,Jane,," "\n' "$header" > google.csv
check 'no addresses at all' 1 'None of the contacts'

echo
if ((failures)); then echo "$failures check(s) failed"; exit 1; fi
echo 'All checks passed'
