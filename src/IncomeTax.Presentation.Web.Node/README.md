# Frontend Asset Build

This project builds the stylesheets and copies the GOV.UK Frontend scripts and static assets into the web project.

Run this build before you run the web project natively, and again when you change stylesheets or frontend packages.

## Prerequisites

- Install Node.js.

## Build Assets

1. Open a terminal in this directory.
2. Run `npm ci` to install the frontend packages.
3. Run `npm run build` to compile the stylesheets and copy the static assets into the web project.
