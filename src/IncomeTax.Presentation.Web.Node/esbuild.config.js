import * as esbuild from "esbuild";
import * as sass from "sass";
import { cpSync, rmSync } from "node:fs";
import { dirname, relative } from "node:path";
import { fileURLToPath } from "node:url";

const stagingDirectory = "./out/";
const outputDirectory = "../IncomeTax.Presentation.Web/wwwroot/";

const sassPlugin = {
    name: "sass",
    setup(build) {
        const packageImporter = new sass.NodePackageImporter(import.meta.dirname);

        build.onLoad({ filter: /\.scss$/ }, ({ path }) => {
            const result = sass.compile(path, {
                importers: [packageImporter],
                quietDeps: true,
                sourceMap: true,
                sourceMapIncludeSources: true
            });

            let contents = result.css;
            if (result.sourceMap) {
                const sourceMap = {
                    ...result.sourceMap,
                    sources: result.sourceMap.sources.map(source =>
                        source.startsWith("file:")
                            ? relative(dirname(path), fileURLToPath(source)).replaceAll("\\", "/")
                            : source
                    )
                };
                const encodedMap = Buffer.from(JSON.stringify(sourceMap)).toString("base64");
                contents += `\n/*# sourceMappingURL=data:application/json;base64,${encodedMap} */`;
            }

            return {
                contents,
                loader: "css",
                resolveDir: dirname(path)
            };
        });
    }
};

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
            sassPlugin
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
