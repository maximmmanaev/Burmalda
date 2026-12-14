// Create the playback context inside the trusted browser gesture, including
// touchend on WebKit. Unity's next Update may already be outside that gesture.
mergeInto(LibraryManager.library, {
  ExpeditionAudioInit: function () {
    if (Module.expeditionAudio) return;
    var state = Module.expeditionAudio = {clips: {}, context: null};
    function unlock() {
      try {
        var ctx = state.context;
        if (!ctx || ctx.state === 'closed') {
          var Context = window.AudioContext || window.webkitAudioContext;
          ctx = state.context = new Context();
          var prime = ctx.createBufferSource();
          prime.buffer = ctx.createBuffer(1, 1, ctx.sampleRate);
          prime.connect(ctx.destination);
          prime.start();
        }
        if (ctx.state !== 'running') ctx.resume().catch(function () {});
      } catch (e) { console.warn('Expedition audio unavailable', e); }
    }
    var events = ['pointerdown', 'pointerup', 'touchend', 'keydown'];
    events.forEach(function (name) { window.addEventListener(name, unlock, true); });
    Module.deinitializers.push(function () {
      events.forEach(function (name) { window.removeEventListener(name, unlock, true); });
      if (state.context) state.context.close();
    });
  },
  ExpeditionAudioLoad: function (id, ptr, length, rate) {
    var state = Module.expeditionAudio;
    if (state) state.clips[id] = {pcm: HEAPF32.slice(ptr >> 2, (ptr >> 2) + length), rate: rate};
  },
  ExpeditionAudioPlay: function (id, volume) {
    var state = Module.expeditionAudio;
    if (!state || !state.context || !state.clips[id]) return 0;
    var ctx = state.context;
    if (ctx.state !== 'running') return 0;
    try {
      var clip = state.clips[id];
      if (!clip.buffer) {
        clip.buffer = ctx.createBuffer(1, clip.pcm.length, clip.rate);
        clip.buffer.getChannelData(0).set(clip.pcm);
      }
      var voice = ctx.createBufferSource();
      voice.buffer = clip.buffer;
      var gain = ctx.createGain();
      gain.gain.value = volume;
      voice.connect(gain);
      gain.connect(ctx.destination);
      voice.start();
      return 1;
    } catch (e) { console.warn('Expedition playback failed', e); return 0; }
  }
});
