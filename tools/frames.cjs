// One strip of independent WebP frames, shared by the Linux and mobile builds.
const fs = require("node:fs");
const sharp = require("sharp");
const root = "checks/portable";
async function main() {
  const parts = [];
  for (let i = 0; i < 240; ++i) {
    const frame = await sharp(root + "/frames/" + i + ".png")
      .webp({quality: 83, alphaQuality: 86, effort: 4}).toBuffer();
    const len = Buffer.alloc(4);
    len.writeUInt32LE(frame.length);
    parts.push(len, frame);
  }
  const bytes = Buffer.concat(parts);
  fs.writeFileSync(root + "/poses.bin", bytes);
  fs.mkdirSync(root + "/android/res/drawable", {recursive:true});
  await sharp("checks/stickers/01-抱心.png").resize(192).png().toFile(root+"/android/res/drawable/paw.png");
  console.log("Encoded 240 frames (" + bytes.length + " bytes)");
}
main().catch(err => { console.error(err); process.exitCode=1; });
