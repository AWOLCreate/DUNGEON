const fs = require("fs");
const [header,...lines] = fs.readFileSync(process.argv[2],"utf8").trim().split(/\r?\n/);
const keys = header.split(",");
const rows=lines.map(line=>Object.fromEntries(line.split(",").map((s,i)=>[keys[i],i===1?s:Number(s)])));
const limits={Walk:.54,Jog:.31,Run:.25,Back:.35,StrafeLeft:.192,StrafeRight:.192};
const range=values=>values.length?[Math.min(...values).toFixed(3),Math.max(...values).toFixed(3)].join(".."):"-";
for(const pass of [0,1,2]){
  console.log("Playback",1/2**pass,"x");
  for(const step of new Set(rows.filter(r=>r.pass===pass).map(r=>r.step))){
    const seq=rows.filter(r=>r.pass===pass&&r.step===step);
    const end=seq.filter(r=>r.t>.65);
    const toe=[],foot=[],sole=[];
    for(let i=1;i<end.length;i++){
      const r=end[i],q=end[i-1],duration=limits[step];
      if(r.phase<duration && r.phase>=q.phase && q.phase>=.04){
        toe.push(Math.hypot(r.toeX-q.toeX,r.toeZ-q.toeZ)*1000);
        if(r.phase<duration*.58)foot.push(Math.hypot(r.ankleX-q.ankleX,r.ankleZ-q.ankleZ)*1000);
      }
      if(Number.isFinite(r.soleY)&&(!duration||r.phase%.5<duration))sole.push(1000*r.soleY);
    }
    console.log(step,seq.length,"m/s",range(end.map(r=>r.speed)),"sole mm",range(sole),limits[step]?"toe step mm "+range(toe)+" ankle "+range(foot):"",step==="Turn"?"yaw "+range(seq.map(r=>r.yaw)):"",step==="Jump"?"flight "+seq.filter(r=>!r.ground).length:"",step==="Attack"?"active "+seq.filter(r=>r.attack).length:"",step==="FirstPerson"?"third "+end.at(-1).third:"",step==="Death"||step==="Revive"?"ragdoll "+end.at(-1).ragdoll:"");
  }
}
