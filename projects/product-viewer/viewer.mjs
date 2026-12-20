import * as THREE from 'https://cdn.jsdelivr.net/npm/three@0.187.0/build/three.module.js'
import { buildScene } from './scene.mjs'

const canvas = document.querySelector('canvas')
const angle = document.querySelector('#angle')
const opening = document.querySelector('#opening')
const output = document.querySelector('output')
const { scene, camera, target, update } = buildScene(THREE)
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true })
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
renderer.shadowMap.enabled = true
renderer.toneMapping = THREE.ACESFilmicToneMapping

function render() {
  const a = THREE.MathUtils.degToRad(Number(angle.value))
  const radius = Math.max(2, 1.36 / camera.aspect)
  camera.position.set(radius * Math.sin(a), 0.98, radius * Math.cos(a))
  camera.lookAt(target)
  update(2 + Number(opening.value) * 0.04)
  renderer.render(scene, camera)
  output.textContent = angle.value + '° · ' + opening.value + '% open'
}

new ResizeObserver(() => {
  const { clientWidth: width, clientHeight: height } = canvas
  if (!width || !height) return
  camera.aspect = width / height
  camera.updateProjectionMatrix()
  renderer.setSize(width, height, false)
  render()
}).observe(canvas)
for (const slider of [angle, opening]) slider.addEventListener('input', render)
let origin
canvas.onpointerdown = event => {
  origin = { x: event.clientX, angle: Number(angle.value) }
  canvas.setPointerCapture(event.pointerId)
}
canvas.onpointermove = event => {
  if (!origin || !canvas.hasPointerCapture(event.pointerId)) return
  const degrees = origin.angle + (event.clientX - origin.x) * 360 / canvas.clientWidth
  angle.value = ((degrees + 180) % 360 + 360) % 360 - 180
  render()
}
document.querySelector('button').onclick = () => {
  angle.value = 25
  opening.value = 0
  render()
}
