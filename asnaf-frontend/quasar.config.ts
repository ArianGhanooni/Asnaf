// Configuration for your app
// https://v2.quasar.dev/quasar-cli-vite/quasar-config-file

import path from 'node:path';
import { fileURLToPath } from 'node:url';
import dotenv from 'dotenv';
import dotenvExpand from 'dotenv-expand';
import { defineConfig } from '#q-app';

const currentDir = path.dirname(fileURLToPath(import.meta.url));

// 1. Load .env if present
const envConfig = dotenv.config({ path: path.join(currentDir, '.env') });
dotenvExpand.expand(envConfig);

// 2. Load .env.example as fallback if .env was missing or incomplete
dotenv.config({ path: path.join(currentDir, '.env.example') });

export default defineConfig((ctx) => {
  const buildNow = new Date();
  const buildVersion = `${buildNow.getFullYear()}.${String(buildNow.getMonth() + 1).padStart(2, '0')}.${String(buildNow.getDate()).padStart(2, '0')}-${String(buildNow.getHours()).padStart(2, '0')}${String(buildNow.getMinutes()).padStart(2, '0')}${String(buildNow.getSeconds()).padStart(2, '0')}`;
  const defaultFallbacks: Record<string, string> = {
    VITE_API_BASE_URL: 'https://asnaf-gateway.ailand.ai',
    VITE_ASNAF_APPLICATION_ID: '2c0c62d7-a320-414d-bdbe-9fde595ba4e7',
    VITE_SESSION_TIMEOUT_MINUTES: '30',
    VITE_NESHAN_MAP_KEY: 'web.6abea31fc107491399e94a1fbef6e417',
    VITE_EXCEPTIONLESS_API_KEY: 'oPeBhIG9Ce3j78AAhZziBUrWkDNBxrXMq6uFhSsf',
    VITE_EXCEPTIONLESS_SERVER_URL: 'https://log.ailand.ai',
  };

  const requiredEnvVars = [
    'VITE_API_BASE_URL',
    'VITE_ASNAF_APPLICATION_ID',
    'VITE_SESSION_TIMEOUT_MINUTES',
    'VITE_NESHAN_MAP_KEY',
    'VITE_EXCEPTIONLESS_API_KEY',
    'VITE_EXCEPTIONLESS_SERVER_URL',
  ];

  for (const key of requiredEnvVars) {
    let val = process.env[key] || process.env[key.replace('VITE_', 'QCLI_')];
    if (!val || !val.trim()) {
      if (defaultFallbacks[key]) {
        process.env[key] = defaultFallbacks[key];
        val = defaultFallbacks[key];
      } else {
        process.env[key] = '';
      }
    }
    const qcliKey = key.replace('VITE_', 'QCLI_');
    if (!process.env[qcliKey] && val) {
      process.env[qcliKey] = val;
    }
  }

  return {
    // https://v2.quasar.dev/quasar-cli-vite/prefetch-feature
    // preFetch: true,

    // app boot file (/src/boot)
    // --> boot files are part of "main.js"
    // https://v2.quasar.dev/quasar-cli-vite/boot-files
    boot: [
      'versionCheck',
      'exceptionless',
      'axios',
      'activityTracker',
    ],

    // https://v2.quasar.dev/quasar-cli-vite/quasar-config-file#css
    css: [
      'app.scss'
    ],

    // https://github.com/quasarframework/quasar/tree/dev/extras
    extras: [
      // 'ionicons-v4',
      // 'mdi-v7',
      // 'fontawesome-v7',
      // 'eva-icons',
      // 'themify',
      // 'line-awesome',

      // 'roboto-font',
      'material-icons', // optional, you are not bound to it
    ],

    // https://v2.quasar.dev/quasar-cli-vite/quasar-config-file#build
    build: {
      env: {
        clientPrefix: ['VITE_', 'QCLI_'],
        VITE_API_BASE_URL: process.env.VITE_API_BASE_URL || process.env.QCLI_API_BASE_URL,
        VITE_ASNAF_APPLICATION_ID: process.env.VITE_ASNAF_APPLICATION_ID || process.env.QCLI_ASNAF_APPLICATION_ID,
        VITE_SESSION_TIMEOUT_MINUTES: process.env.VITE_SESSION_TIMEOUT_MINUTES || process.env.QCLI_SESSION_TIMEOUT_MINUTES,
        VITE_NESHAN_MAP_KEY: process.env.VITE_NESHAN_MAP_KEY || process.env.QCLI_NESHAN_MAP_KEY,
        VITE_EXCEPTIONLESS_API_KEY: process.env.VITE_EXCEPTIONLESS_API_KEY || process.env.QCLI_EXCEPTIONLESS_API_KEY,
        VITE_EXCEPTIONLESS_SERVER_URL: process.env.VITE_EXCEPTIONLESS_SERVER_URL || process.env.QCLI_EXCEPTIONLESS_SERVER_URL,
        VITE_APP_VERSION: buildVersion,
      },
      target: {
        // browser: 'baseline-widely-available',
        // node: 'node22'
      },

      typescript: {
        strict: true,
        vueShim: true
        // extendTsConfig (tsConfig) {}
      },

      // https://v2.quasar.dev/quasar-cli-vite/page-routing-with-vue-router#filename-based-routing
      // filenameBasedRouting: true,

      vueRouterMode: ctx.mode.capacitor ? 'hash' : 'history', // available values: 'hash', 'history'
      // vueRouterBase,

      extendViteConf (viteConf: any) {
        viteConf.resolve = viteConf.resolve || {};
        viteConf.resolve.alias = {
          ...viteConf.resolve.alias,
          'src': path.resolve(currentDir, 'src'),
        };
        viteConf.envPrefix = ['VITE_', 'QCLI_'];
        viteConf.define = {
          ...viteConf.define,
          'import.meta.env.VITE_APP_VERSION': JSON.stringify(buildVersion),
        };
        viteConf.plugins = viteConf.plugins || [];
        viteConf.plugins.push({
          name: 'emit-version-json',
          generateBundle() {
            this.emitFile({
              type: 'asset',
              fileName: 'version.json',
              source: JSON.stringify({ version: buildVersion }),
            });
          },
        });
      },
      // define: {},
      // defineEnv: {}
      // ignorePublicFolder: true,
      // minify: false,
      // distDir

      // extendViteConf (viteConf) {},
      // viteVuePluginOptions: {},

      // to write components with JSX/TSX:
      // https://v2.quasar.dev/quasar-cli-vite/handling-vite#jsx-tsx
      // vueJsx: true,

      // vitePlugins: [
      //   [ 'package-name', { ..pluginOptions.. }, { server: true, client: true } ]
      // ]
    },

    // https://v2.quasar.dev/quasar-cli-vite/quasar-config-file#devserver
    devServer: {
      // vueDevtools: true,
      // https: true,
      open: false // opens browser window automatically
    },

    // https://v2.quasar.dev/quasar-cli-vite/quasar-config-file#framework
    framework: {
      config: {},

      // iconSet: 'material-icons', // Quasar icon set
      lang: 'fa-IR', // Quasar language pack

      // For special cases outside of where the auto-import strategy can have an impact
      // (like functional components as one of the examples),
      // you can manually specify Quasar components/directives to be available everywhere:
      //
      // components: [],
      // directives: [],

      // Quasar plugins
      plugins: ['Notify', 'Dialog', 'LocalStorage', 'Meta', 'Dark']
    },

    // animations: 'all', // --- includes all animations
    // https://v2.quasar.dev/options/animations
    animations: [],

    // https://v2.quasar.dev/quasar-cli-vite/quasar-config-file#sourcefiles
    // sourceFiles: {
    //   rootComponent: 'src/App.vue',
    //   router: 'src/router/index',
    //   store: 'src/store/index',
    //   pwaRegisterServiceWorker: 'src-pwa/register-sw',
    //   pwaServiceWorker: 'src-pwa/sw/custom-sw',
    //   pwaManifestFile: 'src-pwa/manifest.json',
    //   electronMain: 'src-electron/electron-main',
    //   electronPreload: 'src-electron/electron-preload'
    //   bexManifestFile: 'src-bex/manifest.json
    // },

    // https://v2.quasar.dev/quasar-cli-vite/developing-ssr/configuring-ssr
    ssr: {
      /**
       * The default port that the production server should use
       * (gets superseded if process.env.PORT is specified at runtime)
       */
      prodPort: 3000,
      middlewares: [
        'render' // keep this as last one
      ],

      // clientSideRenderingRoutes: [],
      // noPreloadTagRoutes: [],
      // manualStoreSerialization: true,
      // manualStoreSsrContextInjection: true,
      // manualStoreHydration: true,
      // manualPostHydrationTrigger: true,
      // prodScriptNamedExport: false,

      // extendSSRPackageJson (pkgJson) {},
      // extendSSRManifestJson (json) {},
      // extendSSRWebserverConf (rolldownConf) {},

      // pwa: true,
      // pwaOfflineHtmlFilename: 'offline.html', // do NOT use index.html as name!
      // extendSSRGenerateSWOptions (cfg) {},
      // extendSSRInjectManifestOptions (cfg) {},
    },

    // https://v2.quasar.dev/quasar-cli-vite/developing-ssg/configuring-ssg
    ssg: {
      // onSsgRendererError: 'abort',
      // ssgRendererConcurrency: 1,
      // ssgRendererRetryCount: 0,
      // ssgRendererRetryDelay: 1000,
      // ssgRendererDirectoryIndexes: true,
      // error404HtmlFilename: '404.html',
      // clientSideRenderingHtmlFilename: 'csr.html',
      // clientSideRenderingRoutes: [],
      // noPreloadTagRoutes: []

      // extendSSGRendererConf (rolldownConf) {},
      // extendSSGManifestJson (json) {},

      // manualStoreSerialization: true,
      // manualStoreSsrContextInjection: true,
      // manualStoreHydration: true,
      // manualPostHydrationTrigger: true,

      // pwa: true,
      // pwaOfflineHtmlFilename: 'offline.html',
      // extendSSGGenerateSWOptions (cfg) {},
      // extendSSGInjectManifestOptions (cfg) {},
    },

    // https://v2.quasar.dev/quasar-cli-vite/developing-pwa/configuring-pwa
    pwa: {
      workboxMode: 'GenerateSW' // 'GenerateSW' or 'InjectManifest'
      // swFilename: 'sw.js',
      // manifestFilename: 'manifest.json',
      // extendPWAManifestJson (json) {},
      // useCredentialsForManifestTag: true,
      // injectPWAMetaTags: false,
      // extendPWACustomSWConf (rolldownConf) {},
      // extendPWAGenerateSWOptions (cfg) {},
      // extendPWAInjectManifestOptions (cfg) {},
      // extendPWASwTsConfig (tsConfig) {}
    },

    // https://v2.quasar.dev/quasar-cli-vite/developing-cordova-apps/configuring-cordova
    cordova: {},

    // https://v2.quasar.dev/quasar-cli-vite/developing-capacitor-apps/configuring-capacitor
    capacitor: {
      hideSplashscreen: true
    },

    // https://v2.quasar.dev/quasar-cli-vite/developing-electron-apps/configuring-electron
    electron: {
      // extendElectronMainConf (rolldownConf) {},
      // extendElectronPreloadConf (rolldownConf) {},
      // extendElectronPackageJson (pkgJson) {},

      // Electron preload scripts (if any) from /src-electron, WITHOUT file extension
      preloadScripts: [ 'electron-preload' ],

      // specify the debugging port to use for the Electron app when running in development mode
      inspectPort: 5858,

      bundler: 'packager', // 'packager' or 'builder'

      packager: {
        // https://github.com/electron-userland/electron-packager/blob/master/docs/api.md#options

        // OS X / Mac App Store
        // appBundleId: '',
        // appCategoryType: '',
        // osxSign: '',
        // protocol: 'myapp://path',

        // Windows only
        // win32metadata: { ... }
      },

      builder: {
        // https://www.electron.build/configuration

        appId: '-'
      }
    },

    // https://v2.quasar.dev/quasar-cli-vite/developing-browser-extensions/configuring-bex
    bex: {
      // extendBexScriptsConf (rolldownConf) {},
      // extendBexManifestJson (json) {},

      /**
       * The list of extra scripts (js/ts) not in your bex manifest that you want to
       * compile and use in your browser extension. Maybe dynamic use them?
       *
       * Each entry in the list should be a relative filename to /src-bex/
       *
       * @example [ 'my-script.ts', 'sub-folder/my-other-script.js' ]
       */
      extraScripts: []
    }
  }
});
