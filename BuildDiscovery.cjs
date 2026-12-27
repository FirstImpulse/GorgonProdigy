// node BuildDiscovery.cjs <v494 data directory>
const fs=require('node:fs'),path=require('node:path');
const read=k=>JSON.parse(fs.readFileSync(path.join(process.argv[2],k+'.json'),'utf8'));
const items=read('items'),recipes=read('recipes'),skills=read('skills'),npcs=read('npcs'),quests=read('quests'),abilities=read('abilities');
const text=x=>String(x??'').replace(/<[^>]*>/g,'').replace(/\s+/g,' ').trim();
const words=x=>text(x).replace(/([a-z])([A-Z])/g,'$1 $2').replaceAll('_',' ');
const skill=k=>text(skills[k]?.Name||words(k));
const list=x=>Array.isArray(x)?x:x?[x]:[];
const unique=x=>[...new Set(x.filter(Boolean))];
const names=xs=>new Map(Object.values(xs).map(x=>[x.InternalName,text(x.Name||words(x.InternalName))]));
const itemName=names(items),recipeName=names(recipes),abilityName=names(abilities);
const shortNpc=x=>x?.split('/').pop()||'';
const present=k=>npcs[k]?.Name && !/AdminTest|^TestNpc/.test(k);
const skillTable=new Map(Object.values(read('xptables')).map(t=>[t.InternalName,t.XpAmounts]));
const world={People:[],Quests:[],Skills:[],Lessons:[],Rates:[],Places:{},Vaults:{},Titles:{},Areas:{}};
for(const [key,title] of Object.entries(read('playertitles')))world.Titles[key.split('_')[1]]=text(title.Title);
for(const [key,area] of Object.entries(read('areas')))world.Areas[key]=text(area.FriendlyName);
world.Roads={};world.Damage={};world.Slots={};world.Heals=[];
for(const [id,a] of Object.entries(read('areas')))if(a.FriendlyName)world.Roads[world.Areas[id]]=unique((a.AdjacentAreas||[]).map(k=>world.Areas[k]));
const damage=new Map();
for(const a of Object.values(abilities)){
    for(const label of unique([text(a.Name),text(a.InternalName)])){
        if(a.DamageType && a.DamageType!=='None'){
            if(!damage.has(label))damage.set(label,new Set());
            damage.get(label).add(a.DamageType);
        }
        if((a.Keywords||[]).some(k=>['Heal','MajorHeal','MinorHeal','MinorHealTargeted','RestorativeArrow','RestorativeSigil','PsychologyHeal','GolemHealingMist','GolemHealingInjection','HealingInjection','HealingMist','DruidHeal'].includes(k))||a.PvE?.HealthRestored>0)world.Heals.push(label);
    }
}
for(const [k,v] of damage)if(v.size===1)world.Damage[k]=[...v][0];
world.Heals=unique(world.Heals);
world.Books=unique(Object.values(items).filter(x=>(x.Keywords||[]).includes('Book')&&(x.BestowAbility||x.BestowRecipes)).map(x=>text(x.Name)));
const vaults=read('storagevaults');
for(const [key,vault] of Object.entries(vaults)){
    if(vault.NumSlots>0 && !vault.Levels && !vault.EventLevels)world.Slots[words(key.replace(/^\*+/,''))]=vault.NumSlots;
    if(vault.NpcFriendlyName)world.Vaults[words(key.replace(/^\*+/,''))]=text(vault.NpcFriendlyName);
}
const training=new Map(),teaching=read('sources_abilities');
for(const [key,v] of Object.entries(teaching)){
    const a=abilities[key]; if(!a?.Name)continue;
    for(const e of v.entries||[])if(e.type==='Training'&&present(e.npc)){
        if(!training.has(e.npc))training.set(e.npc,[]);
        training.get(e.npc).push(text(a.Name)+(a.Skill?' · '+skill(a.Skill):''));
    }
}
const keywords=new Map();
for(const [k,v] of Object.entries(items))for(const tag of v.Keywords||[]){
    const key=tag.split('=')[0];
    if(!keywords.has(key))keywords.set(key,new Set());
    keywords.get(key).add(+k.slice(5));
}
for(const [k,n] of Object.entries(npcs)){
    if(!present(k))continue;
    const roles=unique((n.Services||[]).flatMap(s=>[words(s.Type),...list(s.Skills).map(skill)]));
    const gifts=(n.Preferences||[]).map(p=>{
        const pos=list(p.Keywords).filter(z=>!z.startsWith('!'));
        const ids=[...keywords.get(pos[0])||[]].filter(i=>list(p.Keywords).every(t=>t.startsWith('!')?!keywords.get(t.slice(1))?.has(i):keywords.get(t)?.has(i)));
        return {Name:text(p.Name||pos.map(words).join(', ')),Like:p.Desire,Favor:words(p.Favor),Items:ids};
    });
    const unlocks=unique((n.Services||[]).filter(s=>s.Favor && s.Favor!=='Despised').map(s=>
        words(s.Favor)+' · '+words(s.Type)+(s.Skills?' · '+list(s.Skills).map(skill).join(', '):'')));
    for(const [rank,count] of Object.entries(vaults[k]?.Levels||{}))if(count)unlocks.push(words(rank)+' · '+count+' storage slots');
    world.People.push({Unlocks:unlocks,Key:k,Name:text(n.Name),Area:text(n.AreaFriendlyName||words(n.AreaName)),Notes:text(n.Desc),Roles:roles,Gifts:gifts,Abilities:unique(training.get(k)||[]).sort()});
}
function reward(r){
    if(r.Recipe)return 'Recipe · '+(recipeName.get(r.Recipe)||words(r.Recipe));
    if(r.Ability)return 'Ability · '+(abilityName.get(r.Ability)||words(r.Ability));
    if(r.Xp)return r.Xp+' '+(r.Skill?skill(r.Skill):words(r.T).replace(/ Xp$/i,''))+' XP';
    if(r.Currency)return r.Amount+' '+(r.Currency==='Gold'?'Councils':words(r.Currency));
    return [r.Credits,words(r.T)].filter(Boolean).join(' ');
}
const codes=new Map(Object.entries(items).map(([k,v])=>[v.InternalName,+k.slice(5)]));
const questNames=names(quests);
function requirement(e){
    if(Array.isArray(e))return e.map(requirement).join(' or ');
    if(e.T==='Or')return list(e.List).map(requirement).join(' or ');
    if(e.T==='MinFavorLevel')return (npcs[shortNpc(e.Npc)]?.Name||words(shortNpc(e.Npc)))+' · '+words(e.Level);
    if(e.T==='MinSkillLevel')return skill(e.Skill)+' level '+e.Level;
    if(e.Quest)return words(e.T)+' · '+(questNames.get(e.Quest)||words(e.Quest));
    return [words(e.T),e.Race,e.DisallowedRace?'except '+e.DisallowedRace:'',e.Flag,e.Level,e.Event,e.Skill].filter(Boolean).join(' ');
}
for(const [k,q] of Object.entries(quests)){
    if(!q.Name)continue;
    const npc=shortNpc(q.QuestNpc),favor=shortNpc(q.FavorNpc);
    const prizes=[...list(q.Rewards).map(reward),...list(q.Rewards_Items).map(x=>(itemName.get(x.Item)||words(x.Item))+' ×'+(x.StackSize||1))];
    if(q.Reward_Favor||q.Rewards_Favor)prizes.push(text(q.Reward_Favor||q.Rewards_Favor)+' favor · '+(npcs[favor]?.Name||words(favor)));
    if(q.Rewards_Description)prizes.push(text(q.Rewards_Description));
    const req=list(q.Requirements);
    const prev=req.filter(e=>e.T==='QuestCompleted').map(e=>e.Quest);
    const next=list(q.FollowUpQuests);
    const extra=req.filter(e=>e.T!=='QuestCompleted').map(requirement).filter(Boolean);
    const order=q.WorkOrderSkill,collect=list(q.Objectives).find(x=>x.Type==='Collect');
    const deliver=order?list(q.Objectives).find(x=>x.Type==='Scripted')?.Description?.replace(/^Deliver to /,''):'';
    const destination=deliver && world.People.find(p=>p.Name===deliver);
    const orderFields=order?{Delivery:text(deliver),DropArea:destination?.Area||(deliver==='Ogamboe'?'Fae Realm':''),
        Units:collect?.Number||1,Goods:collect?.ItemName?[codes.get(collect.ItemName)].filter(Boolean):[...keywords.get(collect?.Target)||[]],
        Pay:list(q.Rewards).find(x=>x.T==='WorkOrderCurrency')?.Amount||0,Trade:skill(order)}:{};
    world.Quests.push({...orderFields,Key:q.InternalName,Previous:prev,Next:next,Requirements:extra,Id:+k.slice(6),Name:text(q.Name),Notes:text(q.Description),Area:text(q.DisplayedLocation||npcs[npc]?.AreaFriendlyName),
        Npc:npc,Favor:favor,Rewards:unique(prizes),Hidden:list(q.Keywords).includes('Lint_NotObtainable'),
        Steps:list(q.Objectives).map(o=>text(o.Description||words(o.Type))+(o.Number>1?' ×'+o.Number:''))});
}
for(const [k,s] of Object.entries(skills)){
    world.Skills.push({Key:k,Name:skill(k),Notes:text(s.Description),Levels:skillTable.get(s.XpTable)||[],
        Hints:Object.entries(s.AdvancementHints||{}).map(([lv,h])=>'Level '+lv+' · '+text(h))});
}
const lookup=new Map(world.Quests.map(q=>[q.Key,q]));
for(const q of world.Quests){
    for(const key of q.Previous){const prev=lookup.get(key);if(prev && !prev.Next.includes(q.Key))prev.Next.push(q.Key);}
}
const sources=read('sources_recipes');
for(const [k,r] of Object.entries(recipes)){
    const id=+k.slice(7);
    for(const e of sources[k]?.entries||[]){
        const who=npcs[e.npc],quest=quests['quest_'+e.questId],item=items['item_'+e.itemTypeId];
        const level=Object.entries(skills[e.skill]?.Rewards||{}).find(([,v])=>list(v.Recipe).includes(r.InternalName))?.[0];
        world.Lessons.push({Id:id,Kind:({NpcGift:'NPC gift',Training:'Trainer',HangOut:'Hang out',Skill:'Skill unlock',Item:'Learn from item'})[e.type]||words(e.type),
            Name:text(who?.Name||quest?.Name||item?.Name||skill(e.skill)||words(e.npc)||e.type),Area:text(who?.AreaFriendlyName||quest?.DisplayedLocation),
            Npc:e.npc||'',Quest:e.questId||0,Item:e.itemTypeId||0,Skill:e.skill||'',Level:Number(level)||0});
    }
    if(r.RewardSkillXp||r.RewardSkillXpFirstTime)world.Rates.push({Id:id,Skill:r.RewardSkill||r.Skill,Repeat:r.RewardSkillXp||0,
        Start:r.RewardSkillXpDropOffLevel??0,Every:r.RewardSkillXpDropOffRate||0,Fraction:r.RewardSkillXpDropOffPct||0});
}
for(const [k,x] of Object.entries(read('sources_items'))){
    const places=unique((x.entries||[]).map(e=>text(npcs[e.npc]?.AreaFriendlyName||quests['quest_'+e.questId]?.DisplayedLocation)));
    if(places.length)world.Places[k.slice(5)]=places.sort();
}
for(const [k,x] of Object.entries(world))console.log(k,Object.keys(x).length);
fs.writeFileSync(path.join(__dirname,'Discovery.gz'),require('node:zlib').gzipSync(JSON.stringify(world),{level:9}));
