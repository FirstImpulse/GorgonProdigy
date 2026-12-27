// node BuildFieldData.cjs <v494 data directory>
const fs=require('node:fs'),path=require('node:path');
const read=k=>JSON.parse(fs.readFileSync(path.join(process.argv[2],k+'.json'),'utf8'));
const items=read('items'), recipes=read('recipes'), skills=read('skills'), npcs=read('npcs'), quests=read('quests');
const text=s=>String(s??'').replace(/<[^>]*>/g,'').replace(/[\t\r\n|~]+/g,' ').trim();
const words=s=>text(s).replace(/([a-z])([A-Z])/g,'$1 $2').replaceAll('_',' ');
const byKey=new Map(),out=[],alternatives=new Map();
for(const [id,item] of Object.entries(items)){
    const tags=new Set((item.Keywords||[]).map(k=>k.split('=')[0]));
    if(item.EquipSlot)tags.add('EquipmentSlot:'+item.EquipSlot);
    for(const k of tags){
        if(!byKey.has(k))byKey.set(k,new Set());
        byKey.get(k).add(+id.slice(5));
    }
}
function ingredient(x){
    const keys=x.ItemKeys||[];
    let key='';
    if(!x.ItemCode){
        key=keys.join('+');
        if(!alternatives.has(key)){
            const positive=keys.filter(k=>!k.startsWith('!'));
            const pool=[...(byKey.get(positive[0])||[])].filter(id=>positive.every(k=>byKey.get(k)?.has(id))
                && keys.filter(k=>k.startsWith('!')).every(k=>!byKey.get(k.slice(1))?.has(id)));
            alternatives.set(key,pool);
        }
    }
    return [x.ItemCode||0,x.StackSize||1,x.ChanceToConsume??1,x.DurabilityConsumed||0,key,text(x.Desc||words(key))].join('~');
}
for(const [key,r] of Object.entries(recipes)){
    const outputs=[...(r.ResultItems||[]),...(r.ProtoResultItems||[])];
    const product=outputs.map(x=>[x.ItemCode,x.StackSize||1,x.PercentChance??1].join('~')).join('|');
    const cost=(r.Costs||[]).map(x=>x.Price+' '+words(x.Currency)).join(', ');
    out.push(['R',key.slice(7),text(r.Name||r.InternalName),text(skills[r.Skill]?.Name||words(r.Skill)),r.SkillLevelReq||0,
        text(r.Description),product,(r.Ingredients||[]).map(ingredient).join('|'),text(cost),r.NumResultItems||0,text(r.InternalName),text(r.Skill),r.RewardSkillXpFirstTime||0].join('\t'));
}
for(const [key,ids] of alternatives)out.push(['K',key,ids.join(',')].join('\t'));
for(const [id,source] of Object.entries(read('sources_items'))){
    const labels=new Set(), crafts=new Set();
    for(const e of source.entries||[]){
        if(e.type==='Recipe'){crafts.add(e.recipeId);continue;}
        const npc=npcs[e.npc],who=npc?[npc.Name,npc.AreaFriendlyName].filter(Boolean).join(' · '):words(e.npc);
        const info=who||e.friendlyName||items['item_'+e.itemTypeId]?.Name||quests['quest_'+e.questId]?.Name;
        const kind=({Monster:'Monster loot',NpcGift:'NPC gift',ResourceInteractor:'Gathering',CraftedInteractor:'Crafting station'})[e.type]||words(e.type);
        if(info!=='(This entity is no longer used)')labels.add(text(kind+(info?'  ·  '+info:'')));
    }
    if(labels.size||crafts.size)out.push(['S',id.slice(5),[...labels].join('|'),[...crafts].join(',')].join('\t'));
}
fs.writeFileSync(path.join(__dirname,'FieldData.gz'),require('node:zlib').gzipSync(out.join('\n')+'\n',{level:9}));
console.log(Object.keys(recipes).length+' recipes, '+alternatives.size+' alternative groups, '+[...alternatives.values()].filter(ids=>ids.length).length+' with item matches');
