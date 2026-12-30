const fs=require("node:fs");
const root="checks/portable";
const template=fs.readFileSync("src/mobile/paw.html","utf8");
const html=template.replace("__POSES__",fs.readFileSync(root+"/poses.bin").toString("base64"));
fs.mkdirSync(root+"/android/assets",{recursive:true});
fs.writeFileSync(root+"/FlaskPaw.html",html);
fs.writeFileSync(root+"/android/assets/index.html",html);
