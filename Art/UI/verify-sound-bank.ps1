param([string]$Root='', [string]$Output='')
$ErrorActionPreference='Stop'
$project=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if(!$Root){$Root=Join-Path $project 'Dungeon-polish/ui-integration-source/Assets/Resources/Resonance'}
if(!$Output){$Output=Join-Path $project 'Dungeon-polish/AudioBankAudit'}
if(!('DungeonWaveAudit' -as [type])){
Add-Type @'
using System;
using System.IO;
using System.Text;
public sealed class DungeonWaveAudit {
    public string Path,Error;
    public int Format,Channels,Rate,Bits;
    public long Frames,FullScaleSamples,NonFinite;
    public double Duration,Peak;
    public bool Silent;
    public static DungeonWaveAudit Read(string path) {
        var r=new DungeonWaveAudit{Path=path};
        try {
            var b=File.ReadAllBytes(path);
            if(b.Length<12 || Encoding.ASCII.GetString(b,0,4)!="RIFF" || Encoding.ASCII.GetString(b,8,4)!="WAVE")
                throw new Exception("Invalid RIFF/WAVE header");
            int data=-1,bytes=0,align=0,valid=0;
            for(int p=12;p+8<=b.Length;) {
                string id=Encoding.ASCII.GetString(b,p,4);
                uint size=BitConverter.ToUInt32(b,p+4);
                long end=(long)p+8+size;
                if(end>b.Length)throw new Exception("Truncated "+id+" chunk");
                int start=p+8;
                if(id=="fmt ") {
                    if(size<16)throw new Exception("Short format chunk");
                    r.Format=BitConverter.ToUInt16(b,start);
                    r.Channels=BitConverter.ToUInt16(b,start+2);
                    r.Rate=BitConverter.ToInt32(b,start+4);
                    align=BitConverter.ToUInt16(b,start+12);
                    r.Bits=BitConverter.ToUInt16(b,start+14);valid=r.Bits;
                    if(r.Format==65534 && size>=40) {
                        valid=BitConverter.ToUInt16(b,start+18);
                        r.Format=BitConverter.ToUInt16(b,start+24);
                    }
                }
                if(id=="data"){data=start;bytes=(int)size;}
                p=(int)end+(int)(size%2);
            }
            if(data<0 || bytes==0 || r.Channels<1 || r.Rate<1 || align<1)throw new Exception("Missing audio data or format");
            if(bytes%align!=0 || align!=r.Channels*(r.Bits/8))throw new Exception("Invalid frame alignment");
            bool pcm=r.Format==1 && (r.Bits==8 || r.Bits==16 || r.Bits==24 || r.Bits==32);
            bool floating=r.Format==3 && (r.Bits==32 || r.Bits==64);
            if(!pcm && !floating)throw new Exception("Unsupported format "+r.Format+"/"+r.Bits);
            int step=r.Bits/8;
            double full=floating?1:1-1/Math.Pow(2,Math.Max(1,valid-1));
            for(int p=data;p<data+bytes;p+=step) {
                double sample;
                if(floating)sample=r.Bits==32?BitConverter.ToSingle(b,p):BitConverter.ToDouble(b,p);
                else if(r.Bits==8)sample=(b[p]-128)/128d;
                else if(r.Bits==16)sample=BitConverter.ToInt16(b,p)/32768d;
                else if(r.Bits==32)sample=BitConverter.ToInt32(b,p)/2147483648d;
                else {int n=b[p]|b[p+1]<<8|b[p+2]<<16;if((n&0x800000)!=0)n|=unchecked((int)0xff000000);sample=n/8388608d;}
                if(double.IsNaN(sample) || double.IsInfinity(sample)){r.NonFinite++;continue;}
                double a=Math.Abs(sample);
                r.Peak=Math.Max(r.Peak,a);
                if(a>=full)r.FullScaleSamples++;
            }
            r.Frames=bytes/align;r.Duration=(double)r.Frames/r.Rate;r.Silent=r.Peak<.000001;
        }
        catch(Exception e){r.Error=e.Message;}
        return r;
    }
}
'@
}
$files=Get-ChildItem -LiteralPath $Root -Recurse -File -Filter '*.wav'
if(!$files){throw "No WAV files found under $Root"}
$results=@($files | ForEach-Object {[DungeonWaveAudit]::Read($_.FullName)})
New-Item -ItemType Directory -Path $Output -Force | Out-Null
$results | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $Output 'files.json') -Encoding utf8
$summary=[ordered]@{
    files=$results.Count
    invalid=@($results | Where-Object {$_.Error}).Count
    nonfinite=@($results | Where-Object {$_.NonFinite -gt 0}).Count
    silent=@($results | Where-Object {$_.Silent}).Count
    full_scale_candidates=@($results | Where-Object {$_.FullScaleSamples -gt 0}).Count
    seconds=($results | Measure-Object Duration -Sum).Sum
}
$summary | ConvertTo-Json | Tee-Object -FilePath (Join-Path $Output 'summary.json')
if($summary.invalid -gt 0 -or $summary.nonfinite -gt 0){throw 'The sound bank contains malformed or nonfinite audio data. See files.json.'}
