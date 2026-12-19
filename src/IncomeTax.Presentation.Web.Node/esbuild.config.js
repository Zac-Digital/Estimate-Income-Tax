import * as esbuild from "esbuild";
import { sassPlugin } from "esbuild-sass-plugin";
import { cpSync, rmSync } from "node:fs";

const stagingDirectory = "./out/";
const outputDirectory = "../IncomeTax.Presentation.Web/wwwroot/";

rmSync(stagingDirectory, { force: true, recursive: true });

try {
    await esbuild.build({
        entryPoints: [
            "application.scss"
        ],
        bundle: true,
        minify: true,
        sourcemap: true,
        external: [
            "/assets/*"
        ],
        plugins: [
            sassPlugin({
                loadPaths: [
                    ".",
                    "node_modules/govuk-frontend/dist"
                ],
                quietDeps: true
            })
        ],
        outfile: `${stagingDirectory}css/application.css`
    });

    cpSync("./node_modules/govuk-frontend/dist/govuk/assets", `${stagingDirectory}assets`, { force: true, recursive: true });
    cpSync("./node_modules/govuk-frontend/dist/govuk/govuk-frontend.min.js", `${stagingDirectory}js/govuk-frontend.min.js`, { force: true });
    cpSync("./node_modules/govuk-frontend/dist/govuk/govuk-frontend.min.js.map", `${stagingDirectory}js/govuk-frontend.min.js.map`, { force: true });

    rmSync(outputDirectory, { force: true, recursive: true });
    cpSync(stagingDirectory, outputDirectory, { force: true, recursive: true });
} finally {
    rmSync(stagingDirectory, { force: true, recursive: true });
}
