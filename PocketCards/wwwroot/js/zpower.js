// 포켓몬 GX의 Z파워 연출을 그래픽 카드(WebGL)로 그립니다. GX 카드의 상세 창을 열 때만 app.js가 받습니다.
// 1. 카드 자리 가운데에 타입별 Z크리스탈(.gx-crystal, ZCrystal.razor)이 나타나 도는 동안, Z파워의 빛줄기가 소용돌이치며 모여들고 납작한 고리가 퍼집니다.
// 2. 크리스탈이 멈추면 고리가 안쪽으로 모이며 힘을 모으다가 BURST에 터지고, 크리스탈 모양의 빛이 두 겹으로 퍼지며 빛 조각이 튑니다.
// 3. 카드가 나타나면(app.css의 gx-card) 타입 색의 Z파워 기운이 카드 둘레에서 불꽃처럼 피어오르고 불티가 날리다가 잦아듭니다.
// 크리스탈 자체는 HTML(SVG)이고 이 셰이더는 그 둘레의 빛을 그립니다. 시간은 CSS 애니메이션(.gx의 mega-clock)을 따라갑니다.
// 뒤쪽(uLayer 0)의 빛살과 기운은 카드 뒤의 캔버스에 옮겨 놓고, 앞쪽(uLayer 1)의 빛줄기와 조각은 카드 앞의 캔버스에 그립니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 자리의 가운데(= 크리스탈의 가운데), y는 위쪽이 +, 시간은 초입니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT, uLayer; uniform vec4 uCard; uniform vec3 uTint;
// APPEAR: 크리스탈이 나타남, SPUN: 크리스탈이 멈춤, BURST: 크리스탈이 터지고 카드가 나타남
const float APPEAR = .15, SPUN = 1., BURST = 1.5, END = 3.6;
const vec3 WHITE = vec3(1.);

float hash(float n) { return fract(sin(n) * 43758.5453); }
float hash3(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
    vec3 i = floor(x), f = fract(x); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float box(vec2 p, vec2 b, float r) { vec2 q = abs(p) - b + r; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - r; }
vec3 rainbow(float h) { return .55 + .45 * cos(6.2832 * (h + vec3(0., .33, .67))); }
// Z파워의 색. 타입 색에 무지갯빛이 조금 어립니다.
vec3 zc(float h) { return mix(uTint, rainbow(h), .22); }
// 네 갈래로 빛나는 반짝임
float star(vec2 d, float s) {
    vec2 a = abs(d) / s;
    return (exp(-a.x * 14.) * exp(-a.y * 1.6) + exp(-a.y * 14.) * exp(-a.x * 1.6)) * .8 + exp(-dot(a, a) * 18.) * 1.4;
}
// 크리스탈 모양(마름모)의 거리. 1이 크리스탈의 테두리입니다(너비 0.44, 높이 0.704, app.css의 .gx-crystal).
float diamond(vec2 p) { return abs(p.x) / .22 + abs(p.y) / .352; }

void main() {
    vec2 p = (gl_FragCoord.xy - uMid) / uUnit;
    float t = uT;
    bool front = uLayer > .5;
    vec2 cc = uCard.xy, hb = uCard.zw, pc = p - cc;
    float dBox = box(pc, hb, hb.x * .05);
    float out_ = 1. - smoothstep(END - .5, END, t);
    float b = t - BURST;
    float on = smoothstep(APPEAR, APPEAR + .15, t) * step(t, BURST + .03);
    float charge = smoothstep(SPUN, BURST, t) * step(t, BURST);
    float pulse = exp(-max(b, 0.) * 4.) * step(0., b);
    float life = smoothstep(0., .12, b) * (1. - smoothstep(1.1, END - BURST, b)) * step(0., b);
    float r = length(p), ang = atan(p.y, p.x);
    vec3 light = vec3(0.);

    if (!front) {
        // 크리스탈 뒤의 빛과 도는 빛살
        light += zc(.1) * exp(-r * 3.5) * on * (.7 + 1.2 * charge);
        float rays = pow(noise(vec3(cos(ang - t * .8) * 4., sin(ang - t * .8) * 4., t * .5)), 3.);
        light += zc(ang * .16 + t * .2) * rays * exp(-r * 1.6) * on * (1. + 2.2 * charge);
        // 터진 뒤 카드 둘레에서 불꽃처럼 피어오르는 Z파워 기운. 위로 갈수록 불길이 길어집니다.
        if (b > 0.) {
            float d = max(dBox, 0.), up = clamp((pc.y + hb.y) / (hb.y * 2.), 0., 1.);
            float n = noise(vec3(pc.x * 9., pc.y * 2.6 - t * 4.5, t * .7)) * .6 + noise(vec3(pc.x * 22., pc.y * 6. - t * 8., t * 1.3)) * .4;
            float reach = (.015 + .2 * n * n * n * 2.2) * (1. + up * 1.4 + max(pc.y - hb.y, 0.) * 2.) * (1. + 1.2 * pulse);
            float f = 1. - smoothstep(reach * .25, reach, d), hot = exp(-d * 45.);
            light += (uTint * 1.7 * f + mix(uTint, WHITE, .55) * f * hot * 1.4 + rainbow(n * 2. + t * .4) * f * (1. - f) * .35 + uTint * exp(-d * 8.) * .35) * life;
            light += zc(.3) * exp(-max(dBox, 0.) * 4.) * pulse * 1.2;
        }
    }

    if (front) {
        if (t < BURST) {
            // 소용돌이치며 크리스탈로 빨려 드는 Z파워 빛줄기. 알갱이마다 꼬리 4개를 그립니다.
            for (int i = 0; i < 28; i++) {
                float k = float(i), f = fract(hash(k) + t * (.75 + .3 * hash(k + 1.)));
                for (int j = 0; j < 4; j++) {
                    float g = f - float(j) * .022;
                    if (g <= 0.) continue;
                    float a = hash(k + 3.) * 6.2832 + g * 4.2, R = mix(1.15, .04, g * g);
                    vec2 d = p - vec2(cos(a), sin(a) * .85) * R;
                    light += zc(hash(k + 7.)) * .00004 / (dot(d, d) + .00003) * (1. - float(j) * .22) * sin(g * 3.1416) * on;
                }
            }
            // 크리스탈을 두르는 납작한 Z파워 고리. 도는 동안은 바깥으로 퍼지고, 힘을 모을 때는 안쪽으로 모입니다.
            float rr = length(p / vec2(1., .32));
            for (int j = 0; j < 3; j++) {
                float ph = fract(t * 1.3 + float(j) / 3.);
                float R = t < SPUN ? mix(.14, .85, ph) : mix(.85, .12, ph);
                light += zc(ph + float(j) * .2) * exp(-pow((rr - R) / .014, 2.)) * sin(ph * 3.1416) * on * (.7 + .6 * charge);
            }
            // 크리스탈 끝에서 깜빡이는 빛
            float tw = .6 + .4 * sin(t * 31.);
            light += WHITE * (star(p - vec2(0., .35), .07) + star(p + vec2(0., .35), .05) * .6) * charge * tw * 1.2;
            light += mix(uTint, WHITE, .6) * exp(-abs(diamond(p) - 1.) * 14.) * charge * charge * .8;
        }

        if (b > 0.) {
            // 크리스탈이 터질 때의 섬광
            light += (WHITE * 1.8 * exp(-r * 3.) + zc(.2) * exp(-r * 1.2) * .9) * exp(-b * 7.) * smoothstep(0., .02, b);
            // 크리스탈 모양의 빛이 두 겹으로 퍼져 나갑니다.
            float m = diamond(p);
            for (int j = 0; j < 2; j++) {
                float fj = float(j), R = 1. + b * (6. + fj * 3.5), w = .1 + b * (.6 + fj * .4);
                light += mix(uTint, WHITE, .45 + fj * .2) * exp(-pow((m - R) / w, 2.)) * exp(-b * (2.4 + fj * 1.4)) * 1.4;
            }
            // 무지개 충격파
            float W = 2.4 * (1. - exp(-b * 3.));
            light += exp(-pow((r - W) / (.02 + b * .06), 2.)) * rainbow(r * .8 - b) * exp(-b * 2.4) * 1.1;
            // 사방으로 튀는 빛 조각
            if (b < 1.2) for (int i = 0; i < 40; i++) {
                float k = float(i), a = hash(k + 11.) * 6.2832;
                vec2 dir = vec2(cos(a), sin(a));
                float sp = .7 + hash(k + 12.) * 1.6;
                vec2 d = p - dir * sp * b * (1. - b * .3) - vec2(0., -.3 * b * b);
                float along = dot(d, dir), side = dot(d, vec2(-dir.y, dir.x));
                float L = .03 + .12 * exp(-b * 3.), s = .004 + .004 * hash(k + 13.);
                light += mix(WHITE, zc(hash(k + 14.)), .5) * exp(-side * side / (s * s) - along * along / (L * L)) * (1. - smoothstep(.5, 1.2, b)) * 1.3;
            }
            // 카드를 한 번 훑고 지나가는 광택
            if (dBox < 0.) {
                float band = exp(-pow(pc.x * .7 + pc.y * .7 - mix(-1.5, 1.5, smoothstep(.05, .9, b)), 2.) * 40.);
                light += (WHITE * .35 + zc(pc.y) * .25) * band * (1. - smoothstep(.9, 1.3, b));
            }
            // 기운에서 위로 날리는 불티
            for (int i = 0; i < 26; i++) {
                float k = float(i), f = fract(hash(k + 20.) + b * (.5 + .4 * hash(k + 21.)));
                float side = hash(k + 22.) * 2. - 1.;
                vec2 pos = cc + vec2(side * hb.x * 1.08 + sin(f * 9. + k) * .03, -hb.y + f * hb.y * 2.6);
                vec2 d = p - pos;
                light += mix(WHITE, zc(hash(k + 23.)), .6) * .00003 / (dot(d, d) + .00002) * sin(f * 3.1416) * life;
            }
            // 카드 둘레에서 반짝이는 빛
            for (int i = 0; i < 12; i++) {
                float k = float(i), ph = fract(hash(k + 30.) + b * (.6 + hash(k + 31.) * .5));
                vec2 pos = cc + (vec2(hash(k + 32.), hash(k + 33.)) - .5) * 2. * hb * 1.15;
                light += mix(WHITE, zc(hash(k + 34.)), .4) * star(p - pos, hb.x * .05) * pow(sin(ph * 3.1416), 4.) * smoothstep(.15, .4, b) * .8;
            }
        }
    }

    light *= out_;
    vec3 col = 1. - exp(-light * 1.2);
    col += (hash3(vec3(gl_FragCoord.xy, t)) - .5) / 160. * step(.004, max(col.r, max(col.g, col.b)));
    col = clamp(col, 0., 1.);
    gl_FragColor = vec4(col, max(col.r, max(col.g, col.b)));
}`;
    let canvas, back, pen, gl, at = {}, ready;

    const setup = () => {
        canvas = document.createElement('canvas');
        back = document.createElement('canvas');
        pen = back.getContext('2d');
        canvas.addEventListener('webglcontextlost', () => { ready = undefined; });
        gl = canvas.getContext('webgl', { premultipliedAlpha: true, antialias: false, depth: false, failIfMajorPerformanceCaveat: true, powerPreference: 'high-performance' });
        if (!gl || !pen) return false;
        const program = gl.createProgram();
        for (const [type, source] of [[gl.VERTEX_SHADER, 'attribute vec2 a; void main() { gl_Position = vec4(a, 0., 1.); }'], [gl.FRAGMENT_SHADER, fragment]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            gl.attachShader(program, shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
            console.warn('Z파워 연출을 준비하지 못했습니다.', gl.getAttachedShaders(program).map(s => gl.getShaderInfoLog(s)).join('\n'));
            return false;
        }
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
        const corner = gl.getAttribLocation(program, 'a');
        gl.enableVertexAttribArray(corner);
        gl.vertexAttribPointer(corner, 2, gl.FLOAT, false, 0, 0);
        for (const name of ['uMid', 'uUnit', 'uT', 'uLayer', 'uCard', 'uTint']) at[name] = gl.getUniformLocation(program, name);
        return true;
    };

    // "#3d8bff" -> [0.24, 0.55, 1]
    const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16) / 255);

    // art: CardArt의 바깥 요소. 연출이 끝나거나 창이 닫히면 끝나는 Promise를 돌려줍니다.
    const play = (art, clock) => new Promise(done => {
        const stage = art.closest('.card-stage').getBoundingClientRect(), box = art.getBoundingClientRect();
        const card = art.querySelector('.gx-card');
        // 왼쪽 칸 전체를 덮되, 긴 상세 창에서는 카드 아래로 반 장까지만 그립니다.
        const width = stage.width, height = Math.min(stage.height, box.bottom - stage.top + box.height / 2);
        canvas.style.cssText = back.style.cssText = `left:${stage.left - box.left}px;top:${stage.top - box.top}px;width:${width}px;height:${height}px`;
        gl.uniform3fv(at.uTint, rgb(/^#[0-9a-f]{6}$/i.test(art.dataset.z ?? '') ? art.dataset.z : '#e6e8ec'));
        // 한 장면을 두 번 그리므로 약 50만 점까지만 그리고, 느리면 더 줄입니다.
        let scale = Math.min(devicePixelRatio || 1, 2, Math.sqrt(5e5 / (width * height))), last = 0, slow = 0;
        const resize = () => {
            back.width = canvas.width = Math.round(width * scale);
            back.height = canvas.height = Math.round(height * scale);
            gl.viewport(0, 0, canvas.width, canvas.height);
            gl.uniform2f(at.uMid, (box.left + box.width / 2 - stage.left) * scale, canvas.height - (box.top + box.height / 2 - stage.top) * scale);
            gl.uniform1f(at.uUnit, box.width * scale);
        };
        resize();
        art.querySelector('.gx-back').prepend(back);
        art.querySelector('.gx').prepend(canvas);
        const frame = now => {
            if (!art.isConnected || clock.playState === 'finished' || clock.playState === 'idle' || gl.isContextLost()) {
                canvas.remove();
                back.remove();
                return done();
            }
            if (last) slow = slow * .9 + Math.min(now - last, 60) * .1;
            last = now;
            if (slow > 24 && scale > .6) { scale *= .75; slow = 0; last = 0; resize(); }
            // 커지는 카드의 지금 위치와 크기(카드 너비 단위, 위쪽이 +)
            const r = card.getBoundingClientRect();
            gl.uniform4f(at.uCard, (r.left + r.width / 2 - box.left - box.width / 2) / box.width, -(r.top + r.height / 2 - box.top - box.height / 2) / box.width,
                r.width / 2 / box.width, r.height / 2 / box.width);
            gl.uniform1f(at.uT, (clock.currentTime ?? 0) / 1000);
            gl.uniform1f(at.uLayer, 0);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            pen.clearRect(0, 0, back.width, back.height);
            pen.drawImage(canvas, 0, 0);
            gl.uniform1f(at.uLayer, 1);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            requestAnimationFrame(frame);
        };
        requestAnimationFrame(frame);
    });

    window.zpower = { prepare: () => ready ??= setup(), play };
})();
