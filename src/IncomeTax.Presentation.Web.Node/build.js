import { cpSync, rmSync } from "node:fs";

const stagingDirectory = "./out/";
const outputDirectory = "../IncomeTax.Presentation.Web/wwwroot/";
const govukDistDirectory = "./node_modules/govuk-frontend/dist/govuk";

rmSync(stagingDirectory, { force: true, recursive: true });

try {
    cpSync(`${govukDistDirectory}/assets`, `${stagingDirectory}assets`, { force: true, recursive: true });
    cpSync(`${govukDistDirectory}/govuk-frontend.min.css`, `${stagingDirectory}css/govuk-frontend.min.css`, { force: true, recursive: true });
    cpSync(`${govukDistDirectory}/govuk-frontend.min.css.map`, `${stagingDirectory}css/govuk-frontend.min.css.map`, { force: true, recursive: true });
    cpSync(`${govukDistDirectory}/govuk-frontend.min.js`, `${stagingDirectory}js/govuk-frontend.min.js`, { force: true, recursive: true });
    cpSync(`${govukDistDirectory}/govuk-frontend.min.js.map`, `${stagingDirectory}js/govuk-frontend.min.js.map`, { force: true, recursive: true });

    rmSync(outputDirectory, { force: true, recursive: true });
    cpSync(stagingDirectory, outputDirectory, { force: true, recursive: true });
} finally {
    rmSync(stagingDirectory, { force: true, recursive: true });
}
