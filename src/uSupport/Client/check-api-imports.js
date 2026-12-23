// Only the repository may import the generated API client. index.ts may too, to set up authentication at startup.
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, resolve, sep } from 'node:path';
import ts from 'typescript';

const api = resolve('src/api');
const allowed = [api + sep, resolve('src/repository') + sep, resolve('src/index.ts')];

const errors = readdirSync('src', { recursive: true })
	.map((file) => resolve('src', file))
	.filter((file) => file.endsWith('.ts') && !allowed.some((path) => file.startsWith(path)))
	.flatMap((file) => {
		const source = readFileSync(file, 'utf8');
		return ts
			.preProcessFile(source)
			.importedFiles.filter(({ fileName }) => fileName.startsWith('.') && join(dirname(file), fileName, sep).startsWith(api + sep))
			.map(({ fileName, pos }) => `${file}:${source.slice(0, pos).split('\n').length} imports ${fileName}`);
	});

if (errors.length) {
	console.error(`Use USupportRepository instead of the generated API client:\n${errors.join('\n')}`);
	process.exit(1);
}
