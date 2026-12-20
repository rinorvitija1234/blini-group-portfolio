export const departments = [
  ['electronics','Electronics & Accessories','Laptop','headphones','#eee7fc'],
  ['beauty','Beauty & Makeup','Sparkles','lipstick','#f7e2eb'],
  ['home','Home & Kitchen','CookingPot','mixer','#e2f0e9'],
  ['personal-care','Personal Care','House','serum','#f5e5eb'],
  ['fashion','Fashion & Accessories','Backpack','backpack','#eee9fb'],
  ['kids','Toys & Kids','ToyBrick','toy','#f9eadb'],
  ['tools','Auto & Tools','Drill','drill','#e5eee3'],
  ['sports','Sport & Fitness','Zap','','#eeefdb'],
];

export const examples = [
  ['wave-headphones','electronics','Headphones','Wave H1 Wireless Headphones','headphones',6990,8990,18,'kufje bluetooth audio kopfhorer','Wireless over-ear headphones with a foldable frame.',{Connection:'Bluetooth','Charging port':'USB-C'},[
    {sku:'DEMO-H1-BLACK',label:'Graphite',attrs:{Color:'Graphite'},price:6990,compare:8990,stock:18,image:'/media/headphones.webp'},
    {sku:'DEMO-H1-STUDIO',label:'Studio Edition',attrs:{Color:'Graphite'},price:7990,compare:0,stock:0,image:'/media/hero.webp'},
  ]],
  ['nova-laptop','electronics','Laptops','NovaBook S14 Laptop, 14″','laptop',52990,59990,7,'laptop kompjuter notebook','A compact laptop with a 14-inch display and a slim graphite body.',{Screen:'14 inches',Memory:'16 GB',Storage:'512 GB SSD'}],
  ['soft-matte-lipstick','beauty','Lip makeup','Soft Matte Lipstick, Rosewood','lipstick',1290,1590,25,'buzekuq grim lipstick makeup nuance schminke','A muted rosewood lipstick shown in a twist-up case.',{Shade:'Rosewood'},[
    {sku:'DEMO-LIP-RW',label:'Rosewood',attrs:{Shade:'Rosewood'},price:1290,compare:1590,stock:25,image:'/media/lipstick.webp'},
  ]],
  ['crisp-air-fryer','home','Small appliances','Crisp Digital Air Fryer, 5 L','air-fryer',7990,9990,10,'friteze kuzhine kitchen air fryer','A countertop air fryer with a removable basket and a digital control panel.',{Capacity:'5 L',Finish:'Matte black'}],
  ['orbit-smartphone','electronics','Phones','Orbit X Smartphone, 128 GB','phone',24990,0,12,'celular telefon cellphone handy','A slim smartphone with a 6.5-inch display and 128 GB storage.',{Display:'6.5 inches',Storage:'128 GB'}],
  ['pulse-controller','electronics','Gaming','Pulse Wireless Game Controller','controller',4490,0,11,'gaming kontrollor lojera','A wireless game controller with dual analog sticks and a textured grip.',{Connection:'Wireless',Color:'Violet'}],
  ['mix-station','home','Small appliances','Mix Station Stand Mixer, 4 L','mixer',12990,0,4,'mikser kuzhine mixer','A stand mixer with a stainless steel bowl and a teal finish.',{Bowl:'4 L',Finish:'Teal'}],
  ['daily-serum','personal-care','Skin care','Daily Face Serum, 30 ml','serum',1890,0,15,'serum lekure skincare face','A face serum in a 30 ml dropper bottle.',{Size:'30 ml'}],
  ['city-backpack','fashion','Bags','City Backpack, Black','backpack',3290,0,8,'cante shpine backpack tasche','A black everyday backpack with a front zip pocket and padded straps.',{Color:'Black'}],
  ['wooden-rainbow','kids','Wooden toys','Wooden Rainbow Stacker','toy',1990,0,14,'lodra femije druri toy spielzeug','A set of nesting wooden arches in a natural wood finish.',{Material:'Wood'}],
  ['studio-notebook','fashion','Stationery','Studio Notebook & Pen Set','notebook',990,0,21,'fletore laps notebook','A lilac spiral notebook paired with a matching pen.',{Color:'Lilac'}],
  ['forge-drill','tools','Power tools','Forge Cordless Drill, 18 V','drill',6990,0,6,'trapan vegla drill bohrer','A compact cordless drill for everyday projects.',{Voltage:'18 V',Color:'Dark green'}],
];

export const demoZones = [
  {country:'XK',name:'Kosovo',shipping:300,cod:true,days:2},
  {country:'DE',name:'Germany',shipping:790,cod:true,days:4},
];
