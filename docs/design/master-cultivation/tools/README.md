# Questionnaire generator

`questions.js` is the single source of the owner questionnaire. `build.js` writes `../08-OWNER-QUESTIONNAIRE.md` and `../OWNER-QUESTIONNAIRE.docx` from it.

```powershell
npm install docx   # in a scratch folder outside the repository; set NODE_PATH to its node_modules if needed
node build.js ..
```

Regenerating overwrites the Word file, including any answers written in it. Copy an answered Word file elsewhere first.
