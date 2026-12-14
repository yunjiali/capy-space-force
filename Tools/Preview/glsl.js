// Turns the project's restricted-dialect HLSL includes into GLSL ES 3.0 for the WebGL preview harness.
// The shader maths is NOT rewritten: the HLSL is compiled as-is behind a handful of #defines.
const fs = require('fs');
const path = require('path');

const SHADER_DIR = path.join(__dirname, '..', '..', 'Assets', '_CapybaraZenForce', 'Resources', 'Shaders');

const PRELUDE = `#version 300 es
precision highp float;
precision highp int;
#define CZF_GLSL 1
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define lerp mix
#define frac fract
#define saturate(x) clamp(x, 0.0, 1.0)
#define atan2(y, x) atan(y, x)
`;

function include(name) {
  return fs.readFileSync(path.join(SHADER_DIR, name), 'utf8').replace(/^﻿/, '');
}

function fragment(includes, body) {
  return PRELUDE + includes.map(include).join('\n') + '\n' + body;
}

module.exports = { fragment, include, SHADER_DIR, PRELUDE };
