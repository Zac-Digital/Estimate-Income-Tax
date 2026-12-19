import * as esbuild from "esbuild";
import { sassPlugin } from "esbuild-sass-plugin";
import { cpSync, rmSync } from "node:fs";

const outputDirectory = "../IncomeTax.Presentation.Web/wwwroot/";

rmSync(outputDirectory, { force: true, recursive: true });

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
    outfile: `${outputDirectory}css/application.css`
});

cpSync("./node_modules/govuk-frontend/dist/govuk/assets", `${outputDirectory}assets`, { force: true, recursive: true });
cpSync("./node_modules/govuk-frontend/dist/govuk/govuk-frontend.min.js", `${outputDirectory}js/govuk-frontend.min.js`, { force: true });
cpSync("./node_modules/govuk-frontend/dist/govuk/govuk-frontend.min.js.map", `${outputDirectory}js/govuk-frontend.min.js.map`, { force: true });
