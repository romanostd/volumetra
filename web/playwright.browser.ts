const WEBGL_WITHOUT_GPU = ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'];

export const browser = {
  launchOptions: {
    executablePath: process.env['CHROME_PATH'],
    args: WEBGL_WITHOUT_GPU,
  },
};
