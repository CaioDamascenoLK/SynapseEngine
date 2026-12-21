import * as pdfjsWorker from 'pdfjs-dist/legacy/build/pdf.worker.mjs'
import * as lib from './convert.mjs'
globalThis.pdfjsWorker=pdfjsWorker
globalThis.EZlabel=lib
