// Regenerate from the Elder Game v494 data and an offline directory of item PNGs.
// node BuildLootCatalog.cjs <data directory> <icon directory>
const fs = require('node:fs'), path = require('node:path');
const [data, art] = process.argv.slice(2);
const read = file => JSON.parse(fs.readFileSync(path.join(data,file + '.json'),'utf8'));
const items = read('items'), attributes = read('attributes'), skills = read('skills'), powers = read('tsysclientinfo');
const rows=[], icons=new Set(), tiers=[];
const words = s => s.replace(/([a-z])([A-Z])/g,'$1 $2');
const clean = s => String(s ?? '').replace(/<[^>]*>/g,'').replace(/\s+/g,' ').trim();
const skillName=k=>skills[k]?.Name||words(k);
const refresh={HEALTH:'Health',POWER:'Power',ARMOR:'Armor',BREATH:'Breath'};
function withIcons(ids,text){
    ids=(ids||[]).slice(0,3);
    ids.forEach(id=>icons.add(id));
    return ids.join(',')+'~'+clean(text);
}
function effect(s) {
    const match = /^\{([^}]+)\}\{([-0-9.]+)\}(?:\{([^}]+)\})?$/.exec(s);
    if (!match) return withIcons([...s.matchAll(/<icon=(\d+)>/g)].map(m=>+m[1]),s);
    const [,key,value,when] = match, attr = attributes[key];
    if (!attr?.Label) throw Error('Unknown attribute ' + key);
    const percent = /Percent|Mod$/.test(attr.DisplayType) || attr.DisplayType==='AsDoubleTimes100';
    const number = percent ? Number((value*100).toFixed(4)) : Number(value);
    const signed=(number>0?'+':'')+number+(percent?'%':'');
    const resource=/^COMBAT_REFRESH_(\w+)_DELTA$/.exec(key);
    if(resource && refresh[resource[1]] && !when)return 'refresh~'+signed+' '+refresh[resource[1]];
    const label=attr.Label.replace(/\s*%$/,'')+(attr.DisplayType==='AsBool'?'':' '+signed);
    return withIcons(attr.IconIds,label+(when?' when '+skillName(when)+' skill active':''));
}
for(const x of Object.values(powers)){
    for(const [key,t] of Object.entries(x.Tiers)){
        const skill=x.Skill && !['Unknown','AnySkill'].includes(x.Skill)?skillName(x.Skill):'';
        tiers.push([x.InternalName+'/'+key.slice(3),t.MinLevel||0,skill,t.SkillLevelPrereq||0,
            t.EffectDescs.map(effect).join('|')].map(clean).join('\t'));
    }
}
const gearSlots={Legs:'Leg Gear',Head:'Head Gear',Feet:'Foot Gear',Hands:'Hand Gear',Chest:'Chest Gear',
    MainHand:'Main Hand',OffHand:'Off Hand',OffHandShield:'Shield',Waist:'Waist Gear'};
for (const [key,x] of Object.entries(items)) {
    const id=Number(key.slice(5)), tags=x.Keywords||[];
    if(!Number.isInteger(id) || !x.Name) throw Error(key);
    const kind=tags.find(t=>/^(Cloth|Leather|Metal|Organic|Wooden)Armor$/.test(t)) ||
        ['Shield','Weapon','Armor','Potion','Food','Tool','Ingredient','Consumable'].find(t=>tags.includes(t));
    const type=[x.EquipSlot,kind].filter(Boolean).map(words).join('  ·  ');
    const req=Object.entries(x.SkillReqs || {}).map(([k,n])=>skillName(k)+' Level '+n);
    if(x.RequiredAppearance) req.push(words(x.RequiredAppearance));
    const effects=(x.EffectDescs||[]).map(effect);
    if(x.FoodDesc && !x.EffectDescs?.includes(x.FoodDesc)) effects.push(effect(x.FoodDesc));
    const notes=[x.AttuneOnPickup && 'Attunes on pickup',x.IsTemporary && 'Temporary',
        x.MaxCarryable && 'May carry '+x.MaxCarryable,x.NumUses>1 && x.NumUses+' uses',
        x.SelfDestructDuration_Hours && 'Expires in '+x.SelfDestructDuration_Hours+' hours'];
    const cost=x.Behaviors?.find(b=>b.MetabolismCost)?.MetabolismCost;
    if(cost) notes.push('Metabolism cost '+cost);
    for(const action of x.Behaviors||[]){
        if(action.UseRequirements?.length) notes.push((action.UseVerb||'Use')+' ('+action.UseRequirements.map(words).join(', ')+')');
    }
    icons.add(x.IconId);
    rows.push([id,x.Name,x.Value,x.IconId,x.MaxStackSize||1,type,req.join(', '),
        effects.join('|'),x.Description,x.DynamicCraftingSummary,notes.filter(Boolean).join('  ·  '),
        x.TSysProfile || x.AllowPrefix || x.AllowSuffix ? 1:0,gearSlots[x.EquipSlot]||words(x.EquipSlot||''),
        x.CraftPoints||0,x.CraftingTargetLevel||0,x.IsSkillReqsDefaults?1:0].map(clean).join('\t'));
}
const pack=[];
for(const id of [...icons].sort((a,b)=>a-b)){
    const file=path.join(art,id+'.png');
    const bytes=fs.readFileSync(fs.existsSync(file)?file:path.join(art,'icon_'+id+'.png'));
    if(bytes.readUInt32BE()!==0x89504e47) throw Error('Invalid icon '+id);
    const header=Buffer.alloc(8);
    header.writeInt32LE(id); header.writeInt32LE(bytes.length,4);
    pack.push(header,bytes);
}
fs.writeFileSync(path.join(__dirname,'LootIcons.bin'),Buffer.concat(pack));
fs.writeFileSync(path.join(__dirname,'LootItems.tsv'),rows.join('\n')+'\n');
fs.writeFileSync(path.join(__dirname,'LootPowers.gz'),require('node:zlib').gzipSync(tiers.join('\n')+'\n',{level:9}));
console.log(rows.length+' items, '+icons.size+' icons');
