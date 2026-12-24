import { writeFileSync } from 'node:fs'
const write = (name, value) => writeFileSync(new URL('../../SaverWeb/'+name, import.meta.url), JSON.stringify(value,null,2)+'\n')
const entries = `
title|HOTO|HOTO
name|Home for Tomorrow|Home for Tomorrow
tag|Catatan keluarga|Family diary
intro|Ibu perlu berobat dan rumah kita bocor. Bisakah kamu mengatur uang selama {days} hari untuk membantu keluarga?|Mom needs care and our roof leaks. Can you make the family budget work in {days} days?
play|Mulai bermain|Start playing
resume|Lanjutkan hari {day}|Continue day {day}
choose|Pilih tokohmu|Choose your character
boy|Anak laki-laki|Boy
girl|Anak perempuan|Girl
how|Cara main|How to play
back|Kembali|Back
next|Lanjut|Next
ok|Mengerti|Got it
mute|Matikan suara|Mute
sound|Nyalakan suara|Sound on
lang|English|Indonesia
day|Hari {day} / {days}|Day {day} / {days}
energy|Energi|Energy
wallet|Dompet|Wallet
saved|Tabungan|Savings
today|Hari ini|Today
home|Rumah|Home
work|Kerja|Work
town|Kota|Town
diary|Catatan|Diary
homeHint|Kerja dulu, lalu jual hasilnya di kota. Sisakan {meal} untuk makan malam.|Work, then sell in town. Keep {meal} for dinner.
readyHint|Energi habis. Jual hasil kerjamu di kota atau akhiri hari di rumah.|Out of energy. Sell your goods in town or end the day at home.
finalHint|Hari terakhir! Ambil tabungan dan selesaikan semua target sebelum tidur.|Last day! Withdraw savings and finish every goal before bed.
repair|Perbaiki rumah|Repair home
fix1|Dinding|Walls
fix2|Atap|Roof
care|Berobat|Care
goals|Target keluarga|Family goals
done|Selesai|Done
sleep|Akhiri hari|End day
kitchen|Dapur|Kitchen
cook|Masak|Cook
cookHint|Masak dengan {fish} ikan dan {wood} kayu untuk menghemat {meal} malam ini.|Use {fish} fish and {wood} wood to save {meal} on tonight’s dinner.
cooked|Makan malam siap. Gratis malam ini!|Dinner is ready. No cost tonight!
meal|Makan malam|Dinner
visit|Temui Ibu|Visit Mom
mom|Ibu|Mom
momHint|“Jangan lupa makan, ya. Kita bisa ke klinik kalau uangnya sudah cukup.”|“Remember to eat. We can go to the clinic when we have enough.” 
better|“Ibu sudah lebih sehat. Terima kasih sudah merawat Ibu!”|“I feel so much better. Thank you for taking care of me!”
forest|Hutan|Forest
shore|Pantai|Shore
workshop|Bengkel|Workshop
job|Bantu tukang|Work a shift
fish|Ikan|Fish
wood|Kayu|Wood
chop|Cari kayu|Chop wood
catch|Memancing|Go fishing
workHint|Tiap kerja memakai {cost} energi. Bandingkan hasil jual hari ini dengan upah langsung.|Each job costs {cost} energy. Compare today’s market value with cash wages.
yield|{qty} × {price}|{qty} × {price}
immediate|Langsung dibayar|Paid now
gained|+{qty} {item}|+{qty} {item}
paid|+{amount}|+{amount}
spent|−{amount}|−{amount}
noEnergy|Energi habis. Pulang untuk istirahat.|No energy left. Head home to rest.
market|Pasar|Market
clinic|Klinik|Clinic
bank|Bank|Bank
townHint|Harga hari ini per barang. Pilih untuk menjual semua stok jenis itu.|Today’s prices are per item. Sell your whole stack of either item.
sell|Jual {qty} {item}|Sell {qty} {item}
empty|Stok kosong|None left
treat|Bayar pengobatan|Pay for care
clinicHint|Biaya ini mencakup pemeriksaan dan obat Ibu.|This covers Mom’s checkup and medicine.
short|Kurang {amount} di dompet.|You need {amount} more in your wallet.
bankHint|Tabungan mendapat bunga {rate} tiap malam dalam simulasi ini. Ambil uang dulu sebelum belanja.|Savings earn {rate} per night in this game. Withdraw before spending.
deposit|Setor|Deposit
withdraw|Ambil semua|Withdraw all
balance|Saldo {amount}|Balance {amount}
repairsHint|Perbaiki dinding dulu, lalu atap. Rumah berubah setiap kali kamu memperbaikinya.|Fix the walls first, then the roof. Watch the cottage change with each repair.
completeHome|Rumah kita sudah nyaman lagi!|Our cottage is cozy again!
bag|Tas|Bag
status|{item} × {qty}|{item} × {qty}
journal|Catatan hari {day}|Day {day} diary
summary|Penghasilan {earned} · Bunga {interest} · Belanja {spent}|Earned {earned} · Interest {interest} · Spent {spent}
leave|Simpan dan keluar|Save & exit
exit|Keluar|Exit
restart|Main lagi|Play again
confirm|Akhiri hari {day}?|End day {day}?
warning|Energi tersisa {energy}. Makan malam hari ini {meal}.|You have {energy} energy left. Dinner costs {meal} today.
last|Ini malam terakhir. Jika target belum selesai, kamu harus mencoba lagi.|This is the last night. Unfinished goals mean you’ll need to try again.
budget|Berapa yang bisa ditabung?|How much can you save?
interestTitle|Berapa bunganya?|How much interest?
interestQ|Setelah makan, saldo menjadi {amount}. Jika bunga {rate} dibulatkan ke bawah, berapa bunga malam ini?|After dinner, savings total {amount}. At {rate}, how much interest will you earn tonight? Round down.
interestHelp|Kalikan saldo dengan suku bunga. Bulatkan ke bawah.|Multiply the balance by the rate and round down.
interestOK|Benar! Bunga {interest} masuk ke tabungan saat kamu tidur.|Correct! Your savings will earn {interest} while you sleep.
bankTitle|Berapa sisa saldo?|What stays in the bank?
bankQ|Besok saldo awalmu {opening}, termasuk bunga. Jika kamu mengambil {price} untuk belanja, berapa sisa di bank?|Tomorrow’s opening balance is {opening} including interest. If you withdraw {price} for supplies, what stays in the bank?
bankHelp|Kurangi saldo awal dengan uang yang kamu ambil.|Subtract the withdrawal from your opening balance.
bankOK|Tepat! {opening} − {price} = {remaining}. Hanya saldo di bank yang mendapat bunga.|Exactly! {opening} − {price} = {remaining}. Only money left in the bank earns interest.
partial|Ambil|Withdraw
nightSave|Tabungkan sisa uang dan tidur|Save the rest and sleep
plan|Rencana malam ini|Tonight’s plan
savedNight|Makan {meal} · Setor {amount} · Bunga {interest}|Dinner {meal} · Deposit {amount} · Interest {interest}
coins|Koin|Coins
toTown|Ke kota|Visit town
noSave|Belum ada tabungan|No savings yet
startFresh|Mulai dari awal|Start over
replace|Ganti catatan lama dengan permainan baru?|Replace your saved game with a new run?
question|Dompetmu berisi {cash}. Sisihkan {meal} untuk makan. Berapa sisa maksimal untuk ditabung?|You have {cash}. Keep {meal} for dinner. What’s the most you can save?
wrongHigh|Uang makan belum cukup. Kurangi isi dompet dengan biaya makan.|That leaves too little for food. Subtract dinner from your wallet.
wrongLow|Masih ada sisa. Kurangi isi dompet dengan biaya makan.|You could save more. Subtract dinner from your wallet.
correct|Tepat! {cash} − {meal} = {amount}. Sisanya masuk tabungan malam ini.|Right! {cash} − {meal} = {amount}. That goes into savings tonight.
night|Tidur|Sleep
dawn|Pagi hari ke-{day}|Day {day} begins
morning|Bunga semalam {interest}. Saldo {amount}. Ambil tabungan di bank untuk belanja.|You earned {interest} overnight. Balance {amount}. Visit the bank to withdraw.
hungry|Uang makan belum cukup. Coba jual stok, ambil tabungan, atau masak. Jika tidur sekarang, permainan berakhir.|Dinner isn’t covered. Try selling goods, withdrawing savings or cooking. Sleeping now ends this run.
win|Rumah kita pulih!|Home sweet home!
won|Ibu sehat, rumah sudah rapi, dan masih ada {amount} untuk besok.|Mom feels better, the house is fixed, and you have {amount} left for tomorrow.
lost|Coba rencana baru|Try a new plan
late|Waktu habis. Coba pilih pekerjaan dengan hasil tertinggi setiap hari.|Time’s up. Try the job with the highest return each day.
missed|Uang makan kurang. Sisihkan biaya makan sebelum memperbaiki rumah.|Dinner went over budget. Set food money aside before repairs.
score|Skor {score}|Score {score}
guide1|Gunakan {energy} energi per hari untuk bekerja. Jual ikan atau kayu di pasar, atau terima upah langsung di bengkel.|Use {energy} energy each day. Sell fish or wood at the market, or earn cash at the workshop.
guide2|Masak atau sisihkan {meal} untuk makan. Tabung sisanya saat tidur, lalu ambil uang di bank besok.|Cook or reserve {meal} for dinner. Save the rest at bedtime and withdraw it at the bank tomorrow.
guide3|Bayar pengobatan Ibu di klinik. Perbaiki dinding dan atap di rumah sebelum hari ke-{days} berakhir.|Pay for Mom’s care at the clinic. Repair both walls and roof at home by the end of day {days}.
unavailable|Penyimpanan lokal tidak tersedia. Tetap buka game ini.|Local saves are unavailable. Keep this game open.
loading|Memuat|Loading
error|Game belum bisa dimuat. Silakan muat ulang.|Unable to start. Please reload.
`.trim().split('\n').map(line=>line.split('|').map(v=>v.trim()))
const strings = i => Object.fromEntries(entries.map(row=>[row[0],row[i]]))
const settings={days:4,energy:3,workCost:1,initialCash:20,meal:12,fishNeeded:1,woodNeeded:1,fishCatch:2,woodBundle:3,
    fishPrices:[16,11,15,13],woodPrices:[8,12,9,11],wage:26,deposit:20,nightRate:0.05,care:110,wall:70,roof:100,
    goalPoints:100,answerPoints:20,bonusPerDay:25,topics:['budgeting','savings','banking'],music:true}
const config={player:{language:'id',country:'ID',currency:'IDR',age:null,ageBracket:{id:3,lowerLimit:15,upperLimit:null},genderCode:'O'},settings,strings:strings(1)}
write('asset-config.json',config)
write('src/en.json',strings(2))
function schema(value,key){
    const type=value===null?['integer','null']:Array.isArray(value)?'array':Number.isInteger(value)?'integer':typeof value
    const result={type,default:value}
    if(type==='object'){
        result.properties=Object.fromEntries(Object.entries(value).map(([k,v])=>[k,schema(v,k)]))
        result.required=Object.keys(value)
    } else if(type==='array') Object.assign(result,{minItems:1,items:key==='topics'?{type:'string',enum:value}:{type:'integer',minimum:1,maximum:10000}})
    else if(type==='integer') Object.assign(result,{minimum:['initialCash','answerPoints','bonusPerDay'].includes(key)?0:1,maximum:['days','energy'].includes(key)?30:10000})
    else if(type==='number') Object.assign(result,{minimum:0,maximum:1})
    else if(type==='string') result.minLength=1
    return result
}
const def=schema(config)
def.properties.player.properties.language.enum=['id','en']
def.properties.player.required=['language']
for(const k of ['age','ageBracket','country','currency','genderCode']) def.properties.player.properties[k].type=[k==='age'?'integer':k==='ageBracket'?'object':'string','null']
write('config.schema.json',{$schema:'https://json-schema.org/draft/2020-12/schema',...def})
