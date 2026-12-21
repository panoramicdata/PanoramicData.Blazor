// Copies the flow grammar's conformance fixtures from PanoramicData.Screenplay, so that the JavaScript grammar runs the
// same cases as the C# reference. Give the path of a PanoramicData.Render checkout, or of an extracted
// PanoramicData.Screenplay package; the default is a checkout beside this repository.
//
//   node PanoramicData.Blazor.Test/Screenplay/sync-fixtures.mjs [path]
import {
	copyFileSync,
	existsSync,
	mkdirSync,
	readdirSync,
	rmSync,
} from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const source = resolve(
	process.argv[2] ?? join(here, "..", "..", "..", "PanoramicData.Render"),
);
const folders = [
	join(source, "PanoramicData.Screenplay", "Flow", "Fixtures"),
	join(source, "fixtures", "flow"),
];
const folder = folders.find((candidate) => existsSync(candidate));
if (!folder) {
	console.error(
		`No flow fixtures in ${source}: expected one of\n  ${folders.join("\n  ")}`,
	);
	process.exit(1);
}

const target = join(here, "Fixtures");
rmSync(target, { recursive: true, force: true });
mkdirSync(target, { recursive: true });
const files = readdirSync(folder).filter((name) => name.endsWith(".json"));
for (const name of files) {
	copyFileSync(join(folder, name), join(target, name));
}

console.log(`Copied ${files.length} fixture files from ${folder}`);
