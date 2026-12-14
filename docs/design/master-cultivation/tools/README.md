# Specification tools

Planning tools only. None of them is game code.

## Original questionnaire

`questions.js` is the single source of the original owner questionnaire. `build.js` writes `../08-OWNER-QUESTIONNAIRE.md` and `../OWNER-QUESTIONNAIRE.docx` from it.

**Known defect:** `build.js` is saved with a double encoding, so its output shows "â€”" where a dash belongs. Do not rerun it over an answered Word file. If a clean regeneration is wanted, fix the encoding of `build.js` first and copy any answered Word file elsewhere.

## Questionnaire Amendment 1

`questions-amendment-1.js` is the source of the amendment. `build-amendment-1.js` writes `../12-QUESTIONNAIRE-AMENDMENT-1.md` and `../OWNER-QUESTIONNAIRE-AMENDMENT-1.docx`. It refuses to write the original questionnaire's file names.

```powershell
npm install docx   # in a scratch folder outside the repository; set NODE_PATH to its node_modules
node build-amendment-1.js ..
```

Regenerating overwrites that Word file, including any answers written in it. Copy an answered Word file elsewhere first.

## Balance model

`balance-model.js` is the cultivation balance model described in `../09-BALANCE-MODEL.md`. It has no dependencies.

```powershell
node balance-model.js > ../10-BALANCE-MODEL-RESULTS.md
```

In Windows PowerShell 5.1, `>` writes UTF-16. Use `cmd /c "node balance-model.js > ..\10-BALANCE-MODEL-RESULTS.md"` or write the output as UTF-8 without a BOM. To change the calibration, edit `TARGETS`, `INVEST` or `BASE` at the top of the script.
