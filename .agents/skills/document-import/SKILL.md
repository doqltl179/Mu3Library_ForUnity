---
name: document-import
description: "Import a document that is maintained outside the repository, such as a planning document or requirements sheet in PDF or spreadsheet form, as a Markdown copy: find the copy an earlier version left, convert the original with the command that copy records, check that no page or sheet was lost, and update the copy in place so Git shows what changed. Use when the user hands over such a document, or a newer version of one the repository already holds."
---
<!-- agentkit:generated from .ai/kit/core/skills/document-import/SKILL.md. Do not edit: change the source, then run `python .ai/kit/tools/agentkit.py sync`. Paths are relative to the project root. -->

# Import Outside Document

## Use When
- The user hands over a document that others keep maintaining outside the repository, and the project's work depends on it.
- A newer version of an imported document arrived.

## Do Not Use When
- The copy is already up to date and the question is what changed in it → `document-change-analyze`.
- The project writes the requirements itself → `requirements-spec-write`.
- The project's own behavior changed and its docs must follow → «Doc Sync Rule» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md).
- The product or a build loads the sheet as data, such as balance values or UI strings → the owner of the code that loads it.
- The material is guidance for agents rather than input to the product → `kit-external-adapt` for the kit, `kit-page-add` for the project wiki.

## Inputs
- The path of the original file, and for an update whatever its author says about what changed.
- The copies the repository already holds, found by their header fields per «Imported Documents» in [documentation.md](.ai/kit/core/wiki/workflows/documentation.md).

## Steps
1. Confirm the original exists and opens. Note its file name, the version it states, and whether it is marked confidential.
2. Find its copy: list the candidates with `rg -l "^converter:" -g "*.md" .`, read the frontmatter at the top of each, and compare its `source` with the original's file name after dropping the version part of both (for example `v1.4`, `_v0.4`, or a date). Without a match, search for the document's title: a copy made before it had a header counts.
   - One copy: it is the target. When the original's version is the same as or older than the copy's, stop and ask the user, unless step 3 called for that version.
   - Several copies: ask the user which one is the target.
   - None: this is a first import.
3. For an update, compare the converter and version the copy names with what is installed here, asking the converter for its version rather than running the stored command. A converter that would have to be downloaded to answer counts as missing. When they match, go on. When the copy names no converter, or it is missing or another version here, settle the converter with the user, then follow the rule for another converter in «Converter»: take steps 4 to 10 for the version the repository holds, and import the new version as the next unit once that merged.
4. Ask the user in one round, with a recommended answer for each: for a first import, the folder and the converter when no existing copy settles them; for any import, the command, as «Converter» requires.
5. Copy the original under a plain name such as `original.pdf` into an empty work folder that Git ignores, per [work-folders.md](.ai/kit/core/wiki/workflows/work-folders.md), and convert it there. Name the output after the copy and use relative paths, so that image links still work after the move.
6. Compare the result with the original: the number of pages or sheets, the first and last heading, and at least one table. A page that is only an image yields no text: it is a gap. Done when every page or sheet is in the result or listed as a gap. When little or no text came out, this converter cannot read the document: stop and ask the user.
7. Check the result and the original per «Exposure», and ask the user what it requires. Nothing enters the repository before they answered.
8. Write the copy: the header, then the converter's output unchanged, and its images in their subfolder.
9. For an update, run `git diff --stat -- <copy>`. When nearly every line changed although the author describes a small change, the held version was not made by the command in its header: treat it as another converter in step 3. When step 3 already led to this import, skip this check. For a first import, add the copy to the folder's index when the project keeps one.
10. Commit the copy, its images, and its index entry, and nothing else, so that a later comparison holds only the author's changes. Then delete the work folder of step 5, which holds the original.

## Output
- The copy's path, its previous and new version, the converter used, and the gaps.
- What fits next: `document-change-analyze` for an update, `requirements-spec-write` for a first import.
