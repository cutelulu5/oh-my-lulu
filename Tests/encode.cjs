// Optional README animation export. The application does not use Node or sharp.
const sharp = require("sharp");
const { spawn } = require("node:child_process");
const path = require("node:path");
const { mkdirSync } = require("node:fs");
const readme = process.argv.includes("--readme");
const visits = process.argv.includes("--visits");
const directory = visits ? "build" : readme ? path.join("Preview", "web") : "Preview";
async function render(name, args) {
  const file = path.join(directory, name + ".webp");
  const processFrames = spawn(path.resolve("build", "Animation.exe"), args, {
    stdio: ["ignore", "pipe", "inherit"], windowsHide: true
  });
  const finished = new Promise((resolve, reject) => {
    processFrames.once("error", reject);
    processFrames.once("close", resolve);
  });
  const header = Buffer.alloc(16);
  let bytes = 0, used = 0, pixels, width, height, count, delay;
  for await (let chunk of processFrames.stdout) {
    if (bytes < 16) {
      const copied = chunk.copy(header, bytes);
      bytes += copied;
      chunk = chunk.subarray(copied);
      if (bytes < 16) continue;
      [width,height,count,delay] = [0,4,8,12].map(at => header.readInt32LE(at));
      pixels = Buffer.allocUnsafe(width * height * count * 3);
    }
    used += chunk.copy(pixels, used);
  }
  if ((await finished) !== 0 || !pixels || used !== pixels.length) throw new Error("Frame stream interrupted");
  // Keep all frames and timings in both the web and local lossless exports.
  const encoding = readme ? { quality: 88, smartSubsample: true } : { quality: 100, lossless: true };
  const info = await sharp(pixels, {raw: {width, height:height*count, channels:3, pageHeight:height}})
    .webp({ ...encoding, effort:4, loop:0, delay:Array(count).fill(delay) })
    .toFile(file);
  const meta = await sharp(file,{animated:true}).metadata();
  if (meta.pages!==count || meta.pageHeight!==height || meta.delay.some(d=>d!==delay)) throw new Error("Animation metadata mismatch");
  console.log(name, meta.pages, "frames,", meta.delay.reduce((a,b)=>a+b,0), "ms,", info.size, "bytes");
}
async function run() {
  mkdirSync(directory, { recursive: true });
  if (visits) return render("Interactions", ["visits"]);
  if (process.argv.includes("--walk")) return render("Walk", ["walk"]);
  if (process.argv.includes("--play")) return render("Play", ["play"]);
  if (readme) {
    await render("Walk", ["walk"]);
    await render("Play", ["play"]);
    await render("Reminder", ["reminder"]);
    await render("Demo", []);
    return;
  }
  if(!process.argv.includes("--reminder")) await render("Expressions", ["expressions"]);
  if(process.argv.includes("--expressions")) return;
  await render("Reminder", ["reminder"]);
  if(process.argv.includes("--reminder")) return;
  await render("Switch", ["switch"]);
  await render("Look", ["look"]);
  await render("Smile", ["smiles"]);
  await render("Demo", []);
}
run().catch(err=>{console.error(err);process.exitCode=1;});
