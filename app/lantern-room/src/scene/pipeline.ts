/**
 * Render pipeline: HDR scene → small warm bloom (bulb only) → ACES filmic,
 * sRGB, vignette and fine grain.
 */
import {
  Camera, HalfFloatType, LinearFilter, Mesh, NoToneMapping, OrthographicCamera, PlaneGeometry, Scene, ShaderChunk,
  ShaderMaterial, Vector2, WebGLRenderer, WebGLRenderTarget,
} from 'three';

const VERT = 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0., 1.); }';

export class Pipeline {
  private hdr: WebGLRenderTarget;
  private quarter: [WebGLRenderTarget, WebGLRenderTarget];
  private sixteenth: [WebGLRenderTarget, WebGLRenderTarget];
  private quad = new Mesh(new PlaneGeometry(2, 2));
  private scene = new Scene();
  private cam = new OrthographicCamera(-1, 1, 1, -1, 0, 1);
  private bright: ShaderMaterial;
  private blur: ShaderMaterial;
  private final: ShaderMaterial;
  private w = 0;
  private h = 0;

  constructor(private renderer: WebGLRenderer, samples: number) {
    renderer.toneMapping = NoToneMapping;
    const rt = (s = 0, depth = false) => new WebGLRenderTarget(4, 4, { type: HalfFloatType, samples: s, depthBuffer: depth, minFilter: LinearFilter, magFilter: LinearFilter });
    this.hdr = rt(samples, true);
    this.quarter = [rt(), rt()];
    this.sixteenth = [rt(), rt()];
    this.bright = new ShaderMaterial({
      uniforms: { tMap: { value: null }, texel: { value: new Vector2() } },
      vertexShader: VERT,
      fragmentShader: /* glsl */ `uniform sampler2D tMap; uniform vec2 texel; varying vec2 vUv;
        vec3 pick(vec2 o){ vec3 c = min(texture2D(tMap, vUv + o * texel).rgb, vec3(24.)); float l = max(c.r, max(c.g, c.b)); return c * smoothstep(3.6, 6.5, l); }
        void main(){ gl_FragColor = vec4((pick(vec2(-1.)) + pick(vec2(1.,-1.)) + pick(vec2(-1.,1.)) + pick(vec2(1.))) * .25, 1.); }`,
      depthTest: false, depthWrite: false,
    });
    this.blur = new ShaderMaterial({
      uniforms: { tMap: { value: null }, dir: { value: new Vector2() } },
      vertexShader: VERT,
      fragmentShader: /* glsl */ `uniform sampler2D tMap; uniform vec2 dir; varying vec2 vUv;
        void main(){ vec3 s = vec3(0.); float t = 0.; for(int i=-8;i<=8;i++){ float f = float(i); float w = exp(-f*f/26.); s += texture2D(tMap, vUv + dir * f).rgb * w; t += w; } gl_FragColor = vec4(s / t, 1.); }`,
      depthTest: false, depthWrite: false,
    });
    this.final = new ShaderMaterial({
      uniforms: {
        tMap: { value: null }, tBloomA: { value: null }, tBloomB: { value: null },
        toneMappingExposure: { value: 1 }, vignette: { value: 1 }, grain: { value: 1 }, time: { value: 0 }, size: { value: new Vector2(1, 1) },
      },
      vertexShader: VERT,
      fragmentShader: /* glsl */ `
        ${ShaderChunk.tonemapping_pars_fragment}
        uniform sampler2D tMap, tBloomA, tBloomB; uniform float vignette, grain, time; uniform vec2 size; varying vec2 vUv;
        float h(vec2 p){ vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
        void main(){
          vec3 c = texture2D(tMap, vUv).rgb;
          c += (texture2D(tBloomA, vUv).rgb * .05 + texture2D(tBloomB, vUv).rgb * .075) * vec3(1., .74, .5);
          c = ACESFilmicToneMapping(c);
          vec2 q = (vUv - .5) * vec2(mix(1., size.x / size.y, .35), 1.);
          c *= 1. - vignette * .42 * smoothstep(.28, .95, length(q));
          c = mix(c * 12.92, 1.055 * pow(max(c, vec3(0.)), vec3(1. / 2.4)) - .055, step(vec3(.0031308), c));
          float t = floor(mod(time, 40.) * 24.);
          float n = h(gl_FragCoord.xy + t * 17.13) + h(gl_FragCoord.yx + t * 9.71 + 91.) - 1.;
          c += n * .018 * grain;
          gl_FragColor = vec4(c, 1.);
        }`,
      depthTest: false, depthWrite: false,
    });
    this.quad.frustumCulled = false;
    this.scene.add(this.quad);
  }

  setSize(w: number, h: number) {
    if (w === this.w && h === this.h) return;
    this.w = w; this.h = h;
    this.hdr.setSize(w, h);
    const q = [Math.max(1, w >> 2), Math.max(1, h >> 2)] as const;
    const s = [Math.max(1, w >> 4), Math.max(1, h >> 4)] as const;
    this.quarter.forEach((t) => t.setSize(...q));
    this.sixteenth.forEach((t) => t.setSize(...s));
  }

  private pass(material: ShaderMaterial, target: WebGLRenderTarget | null) {
    this.quad.material = material;
    this.renderer.setRenderTarget(target);
    this.renderer.render(this.scene, this.cam);
  }

  /** Renders to `target` (or the canvas) at the size given to setSize. */
  render(scene: Scene, camera: Camera, target: WebGLRenderTarget | null, o: { time: number; grain?: number; vignette?: number; exposure?: number }) {
    const r = this.renderer;
    r.setRenderTarget(this.hdr);
    r.clear();
    r.render(scene, camera);

    const b = this.bright.uniforms, g = this.blur.uniforms;
    b.tMap.value = this.hdr.texture;
    b.texel.value.set(1 / this.w, 1 / this.h);
    this.pass(this.bright, this.quarter[0]);
    const soften = (from: WebGLRenderTarget, pair: [WebGLRenderTarget, WebGLRenderTarget]) => {
      g.tMap.value = from.texture; g.dir.value.set(1 / pair[1].width, 0); this.pass(this.blur, pair[1]);
      g.tMap.value = pair[1].texture; g.dir.value.set(0, 1 / pair[0].height); this.pass(this.blur, pair[0]);
    };
    soften(this.quarter[0], this.quarter);
    soften(this.quarter[0], this.sixteenth);

    const f = this.final.uniforms;
    f.tMap.value = this.hdr.texture;
    f.tBloomA.value = this.quarter[0].texture;
    f.tBloomB.value = this.sixteenth[0].texture;
    f.toneMappingExposure.value = o.exposure ?? 1;
    f.vignette.value = o.vignette ?? 1;
    f.grain.value = o.grain ?? 1;
    f.time.value = o.time;
    f.size.value.set(this.w, this.h);
    this.pass(this.final, target);
    r.setRenderTarget(null);
  }

  dispose() {
    [this.hdr, ...this.quarter, ...this.sixteenth].forEach((t) => t.dispose());
    [this.bright, this.blur, this.final].forEach((m) => m.dispose());
    this.quad.geometry.dispose();
  }
}
