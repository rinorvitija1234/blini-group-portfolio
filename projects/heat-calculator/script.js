const calculateBtn = document.getElementById('calculateBtn');
const areaInput = document.getElementById('area');
const heightInput = document.getElementById('height');
const indoorTempInput = document.getElementById('indoorTemp');
const outdoorTempInput = document.getElementById('outdoorTemp');
const insulationInput = document.getElementById('insulation');
const occupantsInput = document.getElementById('occupants');
const spaceTypeInput = document.getElementById('spaceType');

const heatLoadOutput = document.getElementById('heatLoad');
const pumpOutput = document.getElementById('pumpRecommendation');
const airFlowOutput = document.getElementById('airFlow');
const noteOutput = document.getElementById('note');

function formatNumber(value, decimals = 2) {
  return Number(value).toFixed(decimals).replace('.', ',');
}

function getPumpType(temperatureDifference) {
  if (temperatureDifference <= 15) {
    return 'Pompe ajër-ajër ose ajër-uji, me COP të mirë';
  }
  if (temperatureDifference <= 25) {
    return 'Pompe ajër-uji me performancë të lartë';
  }
  return 'Pompe tokë-uji ose pompë me temperaturë të lartë për klima të ftohta';
}

function calculate() {
  const area = Number(areaInput.value);
  const height = Number(heightInput.value);
  const indoorTemp = Number(indoorTempInput.value);
  const outdoorTemp = Number(outdoorTempInput.value);
  const uValue = Number(insulationInput.value);
  const occupants = Number(occupantsInput.value);
  const ventilationRate = Number(document.getElementById('ventilationMode').value);

  const deltaT = Math.max(indoorTemp - outdoorTemp, 1);
  const volume = area * height;
  const heatLoss = area * uValue * deltaT;
  const comfortMargin = 1.1;
  const heatLoadKw = (heatLoss * comfortMargin) / 1000;

  const pumpSizeKw = Math.max(1.5, Math.ceil(heatLoadKw * 10) / 10);
  const recommendedType = getPumpType(deltaT);

  const ventilationFlow = volume * ventilationRate;
  const occupantAir = occupants * 30;
  const requiredAirFlow = Math.max(ventilationFlow, occupantAir);
  const actualACH = requiredAirFlow / volume;

  heatLoadOutput.textContent = `${formatNumber(heatLoadKw)} kW`;
  pumpOutput.textContent = `${formatNumber(pumpSizeKw)} kW — ${recommendedType}`;
  airFlowOutput.textContent = `${formatNumber(requiredAirFlow, 0)} m³/h`;
  document.getElementById('airChangeRateResult').textContent = `${formatNumber(actualACH, 2)} ACH`;

  noteOutput.textContent = `Kalkulimet janë të përgjithshme dhe bazohen në volum, bashkëveprim temperaturash, izolim dhe ajrosje standarde. Për përllogaritje të saktë projektimi, konsultoni një specialst HVAC.`;
}

calculateBtn.addEventListener('click', calculate);
window.addEventListener('load', calculate);
