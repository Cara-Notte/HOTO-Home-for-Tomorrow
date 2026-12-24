import assert from 'node:assert/strict'
import {readFileSync, readdirSync} from 'node:fs'
import {gzipSync} from 'node:zlib'
import {economy} from '../../SaverWeb/src/game.mjs'
const base=new URL('../../SaverWeb/',import.meta.url)
const read=name=>readFileSync(new URL(name,base))
const json=name=>JSON.parse(read(name))
const config=json('asset-config.json'),en=json('src/en.json')
assert.deepEqual(Object.keys(config.strings),Object.keys(en))
const tokens=str=>[...str.matchAll(/\{(\w+)\}/g)].map(m=>m[1]).sort()
for(const k in en){
  assert(en[k].length&&config.strings[k].length)
  assert.deepEqual(tokens(config.strings[k]),tokens(en[k]),k)
}
const schema=json('config.schema.json')
assert.deepEqual(schema.default,config)
function validate(schema,data) {
  const type=data===null?'null':Array.isArray(data)?'array':Number.isInteger(data)?'integer':typeof data
  assert([schema.type].flat().includes(type))
  if(schema.minimum!==undefined)assert(data>=schema.minimum&&data<=schema.maximum)
  if(schema.enum) assert(schema.enum.includes(data))
  if(schema.minLength)assert(data.length>=schema.minLength)
  if(schema.properties&&data)for(const k in schema.properties){
    assert(Object.hasOwn(schema.properties[k],'default'))
    validate(schema.properties[k],data[k])
  }
  if(schema.items) {
    assert(data.length>=schema.minItems)
    data.forEach(x=>validate(schema.items,x))
  }
}
validate(schema,config)
console.log('Validated defaults and bilingual placeholders:',Object.keys(en).length,'keys each')
const rules=economy(config.settings)
let g
const reset=()=>g=rules.fresh('boy')
function perform(action,value) {
  const old=structuredClone(g),out=rules.transition(g,action,value)
  assert.deepEqual(g,old)
  assert(out,action)
  g=out.g
  assert.equal(g.bank+g.cash,config.settings.initialCash+g.earned+g.interest-g.spent)
  return out.events
}
const deny=(action,val)=>assert.equal(rules.transition(g,action,val),undefined,action)
reset()
for(const id of ['repair','care','cook','all','sellFish','sellWood','sleep','withdraw'])deny(id)
perform('deposit');deny('deposit');perform('withdraw')
perform('wood');perform('fish');perform('cook');deny('cook')
assert.equal(rules.dinner(g),0)
perform('job');deny('job');deny('fish');deny('wood')
perform('sellFish');perform('sellWood');deny('sellFish');deny('sellWood')
const q=rules.question(g)
assert.equal(perform('answer',q.choices.find(x=>x!==q.correct))[0][1].correct,false)
assert.equal(perform('answer',q.correct)[0][1].attempt,2)
assert.equal(g.perfect,0)
deny('answer',q.correct);deny('job')
perform('sleep')
assert.equal(g.energy,config.settings.energy)
assert.equal(g.cooked,false)
reset();perform('deposit');perform('sleep');assert.equal(g.result,'missed');deny('sleep')
reset()
for(let day=1;day<=4;day++){
  perform('job')
  if(day<4)perform('answer',rules.question(g).correct)
  perform('sleep')
}
assert.equal(g.result,'late');deny('sleep')
reset()
const route=[
 ['fish wood fish sellFish sellWood',96,'budgeting'],
 ['wood wood job sellWood all repair',5,'savings'],
 ['fish fish fish sellFish all care',81,'banking'],
 ['wood wood job sellWood all repair']
]
for(const [steps,answer,topic] of route){
  for(const id of steps.split(' ')) perform(id)
  if(topic){
    const result=perform('answer',answer)
    assert.deepEqual(result,[['answer',{topic,correct:true,attempt:1}]])
  }
  const events=perform('sleep')
  if(!topic)assert.deepEqual(events.map(e=>e[0]),['progress','levelComplete','score','complete'])
}
assert.equal(g.result,'won');assert.equal(rules.score(g),433);deny('sleep')
console.log('Passed transaction guards, cooking, retry, energy reset, two loss routes, three topics, win, score and terminal guards.')
const files=readdirSync(base,{recursive:true,withFileTypes:true}).filter(d=>d.isFile())
const sizes=files.map(d=>readFileSync(d.parentPath+'/'+d.name))
console.log('Static folder incl. schema and notices:',sizes.reduce((sum,b)=>sum+b.length,0),'bytes raw,',sizes.reduce((sum,b)=>sum+gzipSync(b).length,0),'bytes with per-file gzip.')
