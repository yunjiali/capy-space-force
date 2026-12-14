// Browser-side helper (injected into a blank page): a tiny HDR quad renderer with bloom and tone mapping.
// It approximates the URP post stack well enough to judge shader maths; it is not Unity's renderer.
window.CZF = (function () {
  let gl, canvas, W, H, hdr, quadVao, progs = {}, bloomChain = [];
  const VS = `#version 300 es
  layout(location=0) in vec2 aPos;           // -1..1 unit quad
  uniform vec2 uCentre, uAxisX, uAxisY;      // quad centre and half-extent axes in world units
  uniform vec2 uLocalScale, uLocalOffset;    // local = aPos * scale + offset
  uniform vec4 uView;                        // world rect: cx, cy, halfW, halfH
  out vec2 vLocal; out vec2 vUv;
  void main() {
    vec2 w = uCentre + uAxisX * aPos.x + uAxisY * aPos.y;
    vLocal = aPos * uLocalScale + uLocalOffset;
    vUv = aPos * 0.5 + 0.5;
    gl_Position = vec4((w - uView.xy) / uView.zw, 0.0, 1.0);
  }`;
  function compile(type, src) {
    const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) {
      const log = gl.getShaderInfoLog(s);
      const lines = src.split('\n').map((l, i) => (i + 1) + ': ' + l);
      const m = /ERROR: \d+:(\d+)/.exec(log); const at = m ? parseInt(m[1]) : 0;
      throw new Error('shader compile failed:\n' + log + '\n' + lines.slice(Math.max(0, at - 4), at + 3).join('\n'));
    }
    return s;
  }
  function program(name, fsSrc, vsSrc) {
    const p = gl.createProgram();
    gl.attachShader(p, compile(gl.VERTEX_SHADER, vsSrc || VS)); gl.attachShader(p, compile(gl.FRAGMENT_SHADER, fsSrc));
    gl.bindAttribLocation(p, 0, 'aPos'); gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('link failed: ' + gl.getProgramInfoLog(p));
    p.uniforms = {};
    const n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS);
    for (let i = 0; i < n; i++) { const u = gl.getActiveUniform(p, i); p.uniforms[u.name] = { loc: gl.getUniformLocation(p, u.name), type: u.type }; }
    progs[name] = p; return p;
  }
  function target(w, h) {
    const tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    const fb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, fb);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
    return { tex, fb, w, h };
  }
  function init(w, h) {
    W = w; H = h; canvas = document.createElement('canvas'); canvas.width = w; canvas.height = h; document.body.appendChild(canvas);
    gl = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true });
    if (!gl.getExtension('EXT_color_buffer_float')) throw new Error('no float render targets');
    gl.getExtension('OES_texture_float_linear');
    quadVao = gl.createVertexArray(); gl.bindVertexArray(quadVao);
    const b = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, b);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
    hdr = target(w, h);
    let bw = w >> 1, bh = h >> 1;
    for (let i = 0; i < 6 && bw > 8 && bh > 8; i++) { bloomChain.push({ a: target(bw, bh), b: target(bw, bh) }); bw >>= 1; bh >>= 1; }
    const FSQ = `#version 300 es
    layout(location=0) in vec2 aPos; out vec2 vUv; void main(){ vUv = aPos*0.5+0.5; gl_Position = vec4(aPos,0.0,1.0); }`;
    program('__down', `#version 300 es
    precision highp float; in vec2 vUv; out vec4 o; uniform sampler2D uTex; uniform vec2 uTexel; uniform float uThreshold; uniform float uKnee;
    void main(){ vec3 c = vec3(0.0);
      c += texture(uTex, vUv + uTexel*vec2(-1.0,-1.0)).rgb; c += texture(uTex, vUv + uTexel*vec2(1.0,-1.0)).rgb;
      c += texture(uTex, vUv + uTexel*vec2(-1.0,1.0)).rgb; c += texture(uTex, vUv + uTexel*vec2(1.0,1.0)).rgb; c *= 0.25;
      if (uThreshold > 0.0) { float br = max(c.r, max(c.g, c.b)); float soft = clamp(br - uThreshold + uKnee, 0.0, 2.0*uKnee); soft = soft*soft/(4.0*uKnee+1e-4);
        c *= max(soft, br - uThreshold) / max(br, 1e-4); }
      o = vec4(c, 1.0); }`, FSQ);
    program('__blur', `#version 300 es
    precision highp float; in vec2 vUv; out vec4 o; uniform sampler2D uTex; uniform vec2 uDir;
    void main(){ vec3 c = texture(uTex, vUv).rgb * 0.227027;
      c += (texture(uTex, vUv + uDir*1.3846).rgb + texture(uTex, vUv - uDir*1.3846).rgb) * 0.316216;
      c += (texture(uTex, vUv + uDir*3.2308).rgb + texture(uTex, vUv - uDir*3.2308).rgb) * 0.070270; o = vec4(c,1.0); }`, FSQ);
    program('__add', `#version 300 es
    precision highp float; in vec2 vUv; out vec4 o; uniform sampler2D uTex; uniform float uGain; void main(){ o = vec4(texture(uTex, vUv).rgb * uGain, 1.0); }`, FSQ);
    program('__final', `#version 300 es
    precision highp float; in vec2 vUv; out vec4 o; uniform sampler2D uTex, uBloom; uniform float uBloomIntensity, uExposure, uVignette;
    vec3 tonemap(vec3 x){ // range reduction that keeps hue (in the spirit of URP's Neutral tonemapper): linear below 0.6, soft shoulder above
      float m = max(x.r, max(x.g, x.b)); if (m <= 0.6) return x; float y = 0.6 + (m - 0.6) / (1.0 + (m - 0.6) / 0.4); 
      vec3 c = x * (y / m); float over = clamp((m - 1.0) / 6.0, 0.0, 1.0); return mix(c, vec3(y), over * over); }
    void main(){ vec3 c = texture(uTex, vUv).rgb + texture(uBloom, vUv).rgb * uBloomIntensity; c *= uExposure;
      vec2 d = vUv - 0.5; c *= 1.0 - uVignette * dot(d,d);
      c = tonemap(c); o = vec4(pow(clamp(c,0.0,1.0), vec3(1.0/2.2)), 1.0); }`, FSQ);
    return gl;
  }
  function setUniforms(p, u) {
    for (const k in u) {
      const info = p.uniforms[k]; if (!info) continue; const v = u[k];
      switch (info.type) {
        case gl.FLOAT: gl.uniform1f(info.loc, v); break;
        case gl.INT: case gl.BOOL: case gl.SAMPLER_2D: gl.uniform1i(info.loc, v); break;
        case gl.FLOAT_VEC2: gl.uniform2fv(info.loc, v); break;
        case gl.FLOAT_VEC3: gl.uniform3fv(info.loc, v); break;
        case gl.FLOAT_VEC4: gl.uniform4fv(info.loc, v); break;
        default: throw new Error('uniform type not handled: ' + k);
      }
    }
  }
  let view = [0, 0, 8, 4.5];
  function begin(viewRect, clear) {
    view = viewRect; gl.bindFramebuffer(gl.FRAMEBUFFER, hdr.fb); gl.viewport(0, 0, W, H);
    gl.clearColor(clear[0], clear[1], clear[2], 1); gl.clear(gl.COLOR_BUFFER_BIT);
    gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);   // premultiplied: rgb adds, alpha occludes
  }
  // quad: {centre:[x,y], axisX:[x,y], axisY:[x,y], localScale:[sx,sy], localOffset:[ox,oy]}
  function quad(name, q, uniforms) {
    const p = progs[name]; gl.useProgram(p); gl.bindVertexArray(quadVao);
    setUniforms(p, { uCentre: q.centre, uAxisX: q.axisX, uAxisY: q.axisY, uLocalScale: q.localScale || [1, 1], uLocalOffset: q.localOffset || [0, 0], uView: view });
    setUniforms(p, uniforms || {}); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
  }
  function fsq(name, tgt, uniforms, tex, tex2) {
    const p = progs[name]; gl.useProgram(p); gl.bindFramebuffer(gl.FRAMEBUFFER, tgt ? tgt.fb : null); gl.viewport(0, 0, tgt ? tgt.w : W, tgt ? tgt.h : H);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, tex);
    if (tex2) { gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, tex2); }
    setUniforms(p, Object.assign({ uTex: 0, uBloom: 1 }, uniforms)); gl.bindVertexArray(quadVao); gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
  }
  function finish(opts) {
    opts = Object.assign({ bloom: 0.85, threshold: 0.95, scatter: 0.62, exposure: 1.0, vignette: 0.35 }, opts || {});
    gl.disable(gl.BLEND);
    let src = hdr;
    for (let i = 0; i < bloomChain.length; i++) {
      const lv = bloomChain[i];
      fsq('__down', lv.a, { uTexel: [1 / src.w, 1 / src.h], uThreshold: i === 0 ? opts.threshold : 0.0, uKnee: 0.5 }, src.tex);
      fsq('__blur', lv.b, { uDir: [1 / lv.a.w, 0] }, lv.a.tex); fsq('__blur', lv.a, { uDir: [0, 1 / lv.a.h] }, lv.b.tex);
      src = lv.a;
    }
    gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE);
    for (let i = bloomChain.length - 1; i > 0; i--) fsq('__add', bloomChain[i - 1].a, { uGain: opts.scatter }, bloomChain[i].a.tex);
    gl.disable(gl.BLEND);
    fsq('__final', null, { uBloomIntensity: opts.bloom, uExposure: opts.exposure, uVignette: opts.vignette }, hdr.tex, bloomChain[0].a.tex);
    return canvas.toDataURL('image/png');
  }
  return { init, program, begin, quad, finish };
})();
