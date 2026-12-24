import { cpSync, rmSync } from "node:fs";

const outputDirectory = "../IncomeTax.Presentation.Web/wwwroot/";
const govukDistDirectory = "./node_modules/govuk-frontend/dist/govuk";

rmSync(outputDirectory, { force: true, recursive: true });

cpSync(`${govukDistDirectory}/assets`, `${outputDirectory}assets`, { force: true, recursive: true });
cpSync(`${govukDistDirectory}/govuk-frontend.min.css`, `${outputDirectory}css/govuk-frontend.min.css`, { force: true, recursive: true });
cpSync(`${govukDistDirectory}/govuk-frontend.min.css.map`, `${outputDirectory}css/govuk-frontend.min.css.map`, { force: true, recursive: true });
cpSync(`${govukDistDirectory}/govuk-frontend.min.js`, `${outputDirectory}js/govuk-frontend.min.js`, { force: true, recursive: true });
cpSync(`${govukDistDirectory}/govuk-frontend.min.js.map`, `${outputDirectory}js/govuk-frontend.min.js.map`, { force: true, recursive: true });
