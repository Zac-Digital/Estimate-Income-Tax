# Estimate Income Tax - Node

This project contains the GOV.UK frontend library as well as a bundle, minify and copy build system.

Run this build before you run the web project natively, and when you change stylesheets or the GOV.UK Frontend library.

## Instructions

In a terminal..

### Prerequisites

1. Node.js "Krypton" LTS or Later

### Running

1. Execute `npm i`
2. Execute `npm run build`

The program will then take the JS, CSS, and other assets of the GOV.UK frontend, bundle and minify them, and copy the result to the `wwwroot` folder located in the `IncomeTax.Presentation.Web` .NET project.
