/** Procedural surfaces, painted on the GPU once at startup. No image files are used. */
import {
  HalfFloatType, LinearFilter, LinearMipmapLinearFilter, Mesh, MirroredRepeatWrapping,
  NoColorSpace, NoToneMapping, OrthographicCamera, PlaneGeometry, RepeatWrapping, Scene, ShaderMaterial, SRGBColorSpace, Texture, UnsignedByteType,
  WebGLRenderer, WebGLRenderTarget, Color,
} from 'three';

const NOISE = /* glsl */ `
float hash(vec2 p){ uvec2 q = uvec2(ivec2(p) + 32768); q = q * 1664525u + 1013904223u; q.x += q.y * 1664525u; q.y += q.x * 1664525u; q ^= q >> 16u; q.x += q.y * 1664525u; return float((q.x ^ (q.x >> 16u)) & 0xffffffu) / 16777215.; }
float vnoise(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*f*(f*(f*6.-15.)+10.);
  return mix(mix(hash(i), hash(i+vec2(1,0)), f.x), mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)), f.x), f.y); }
float fbm(vec2 p){ float a = .5, s = 0.; for(int i=0;i<6;i++){ s += a*vnoise(p); p = p*2.03 + 17.7; a *= .5; } return s; }
`;

export interface Surface { color: Texture; relief: Texture; dispose(): void }

/** `bytes` keeps a surface at a quarter of the memory, for values between 0 and 1. */
function paint(renderer: WebGLRenderer, w: number, h: number, body: string, uniforms: Record<string, { value: unknown }>, wrap: 'mirror' | 'repeat', bytes: boolean, color: boolean) {
  const target = new WebGLRenderTarget(w, h, {
    type: bytes ? UnsignedByteType : HalfFloatType, colorSpace: bytes && color ? SRGBColorSpace : NoColorSpace,
    generateMipmaps: true, minFilter: LinearMipmapLinearFilter, magFilter: LinearFilter, depthBuffer: false,
  });
  const mode = wrap === 'mirror' ? MirroredRepeatWrapping : RepeatWrapping;
  target.texture.wrapS = target.texture.wrapT = mode;
  target.texture.anisotropy = renderer.capabilities.getMaxAnisotropy();
  const material = new ShaderMaterial({
    uniforms,
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0., 1.); }',
    fragmentShader: `varying vec2 vUv; ${NOISE} ${body}`,
    depthTest: false, depthWrite: false,
  });
  const scene = new Scene();
  const quad = new Mesh(new PlaneGeometry(2, 2), material);
  scene.add(quad);
  const before = renderer.toneMapping;
  renderer.toneMapping = NoToneMapping;
  renderer.setRenderTarget(target);
  renderer.render(scene, new OrthographicCamera(-1, 1, 1, -1, 0, 1));
  renderer.setRenderTarget(null);
  renderer.toneMapping = before;
  quad.geometry.dispose();
  material.dispose();
  return target;
}

function surface(renderer: WebGLRenderer, w: number, h: number, code: string, uniforms: Record<string, { value: unknown }>, wrap: 'mirror' | 'repeat', bytes = false): Surface {
  // relief: r = height (bump), g = roughness, b = metalness
  const color = paint(renderer, w, h, `${code} void main(){ vec3 c; vec3 r; surf(vUv, c, r); gl_FragColor = vec4(c, 1.); }`, uniforms, wrap, bytes, true);
  const relief = paint(renderer, w, h, `${code} void main(){ vec3 c; vec3 r; surf(vUv, c, r); gl_FragColor = vec4(r, 1.); }`, uniforms, wrap, bytes, false);
  return { color: color.texture, relief: relief.texture, dispose() { color.dispose(); relief.dispose(); } };
}

export interface WoodOptions { dark: string; light: string; size: [number, number]; seed?: number; rings?: number; gloss?: number; px?: [number, number] }

/** Wood with the grain running along U. `size` is how many scene units one tile covers. */
export function wood(renderer: WebGLRenderer, o: WoodOptions): Surface {
  const [w, h] = o.px ?? [1024, 512];
  return surface(renderer, w, h, /* glsl */ `
    uniform vec3 dark, light; uniform vec2 size; uniform float seed, rings, gloss;
    void surf(vec2 uv, out vec3 c, out vec3 r){
      vec2 p = uv * size + seed * 3.1;
      float warp = fbm(p * vec2(.16, .55)) * 2.4 + fbm(p * vec2(.5, 2.2)) * .35;
      float ring = p.y * rings + warp * rings * .9;
      float f = fract(ring);
      float line = smoothstep(.62, .95, f) * (1. - smoothstep(.95, 1., f)) * (.4 + .6 * vnoise(vec2(floor(ring) * 3.7, p.x * .25)));
      float fiber = fbm(p * vec2(2.6, 58.));
      float fine = vnoise(p * vec2(5., 190.));
      float pore = smoothstep(.70, .92, vnoise(p * vec2(4.5, 120.) + 7.)) * smoothstep(.35, .7, vnoise(p * vec2(1.1, 9.)));
      float broad = fbm(p * vec2(.3, .8) + 31.);
      float t = clamp(.5 + (fiber - .5) * 1.05 + (broad - .5) * .5 - line * .42, 0., 1.);
      c = mix(dark, light, t) * (.86 + .28 * fine) * (1. - .42 * pore);
      float height = .55 + (fiber - .5) * .5 + (fine - .5) * .25 - pore * .6;
      r = vec3(height, clamp(gloss + (fiber - .5) * .22 + pore * .25 + (broad - .5) * .16, .05, 1.), 0.);
    }`,
  {
    dark: { value: new Color(o.dark) }, light: { value: new Color(o.light) }, size: { value: o.size },
    seed: { value: o.seed ?? 1 }, rings: { value: o.rings ?? 1.6 }, gloss: { value: o.gloss ?? 0.48 },
  }, 'mirror', true);
}

/** Matte plaster: only tone (r of color, around 1) and relief, tinted by the wall material. */
export function plaster(renderer: WebGLRenderer): Surface {
  return surface(renderer, 512, 512, /* glsl */ `
    void surf(vec2 uv, out vec3 c, out vec3 r){
      vec2 p = uv * 8.;
      float broad = fbm(p * .7 + 3.);
      float trowel = fbm(p * vec2(1.6, 3.4) + fbm(p * 1.3) * 2.);
      float grit = fbm(p * 34.);
      float speck = vnoise(p * 120.);
      c = vec3(1. + (broad - .5) * .16 + (trowel - .5) * .1 + (grit - .5) * .10 + (speck - .5) * .035);
      float pit = smoothstep(.74, .9, vnoise(p * 26. + 9.));
      r = vec3(.5 + (trowel - .5) * .55 + (grit - .5) * .5 + (speck - .5) * .12 - pit * .16, .93, 0.);
    }`, {}, 'mirror');
}

/** Fine brushed streaks along U; r = height, g = roughness multiplier. */
export function brushed(renderer: WebGLRenderer): Surface {
  return surface(renderer, 512, 512, /* glsl */ `
    void surf(vec2 uv, out vec3 c, out vec3 r){
      float s = vnoise(uv * vec2(10., 520.)) * .6 + vnoise(uv * vec2(26., 900.)) * .4;
      float b = fbm(uv * vec2(4., 9.));
      c = vec3(.86 + s * .2 + (b - .5) * .1);
      r = vec3(s, .62 + s * .38 + (b - .5) * .2, 1.);
    }`, {}, 'repeat');
}
