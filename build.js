const { build } = require('vite');
const { resolve } = require('path');

(async () => {
  console.log('Building Content Script...');
  await build({
    configFile: false, // ルートのvite.config.jsを無視して個別設定で動かす
    build: {
      emptyOutDir: true,
      minify: false,
      rollupOptions: {
        input: resolve(__dirname, 'src/js/src/ContentScript.js'),
        output: {
          entryFileNames: 'content.js',
          format: 'iife',
          name: 'ContentScript'
        }
      },
      outDir: 'dist'
    }
  });

  console.log('Building Options Page...');
  await build({
    configFile: false,
    build: {
      emptyOutDir: false,
      minify: false,
      rollupOptions: {
        input: resolve(__dirname, 'options.html'),
        output: {
          entryFileNames: 'options.js',
          assetFileNames: '[name].[ext]'
        }
      },
      outDir: 'dist'
    }
  });
  console.log('Build completed successfully.');
})();
