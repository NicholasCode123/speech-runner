mergeInto(LibraryManager.library, {
  $WebMic: { queue: [], ctx: null, stream: null, node: null },

  WebMicStart__deps: ['$WebMic'],
  WebMicStart: function (rate) {
    if (WebMic.ctx) return;
    var ctx = new (window.AudioContext || window.webkitAudioContext)();
    WebMic.ctx = ctx;
    navigator.mediaDevices.getUserMedia({ audio: true }).then(function (stream) {
      var node = ctx.createScriptProcessor(2048, 1, 1);
      var ratio = ctx.sampleRate / rate, pos = 0, sum = 0, n = 0;
      node.onaudioprocess = function (e) {
        var x = e.inputBuffer.getChannelData(0);
        for (var i = 0; i < x.length; i++) {
          sum += x[i]; n++; pos++;
          if (pos >= ratio) { WebMic.queue.push(sum / n); pos -= ratio; sum = 0; n = 0; }
        }
      };
      ctx.createMediaStreamSource(stream).connect(node);
      node.connect(ctx.destination);
      WebMic.stream = stream;
      WebMic.node = node;
    }).catch(function (err) { console.error('Mic ditolak/gagal: ' + err); });
  },

  WebMicRead__deps: ['$WebMic'],
  WebMicRead: function (ptr, length) {
    if (WebMic.ctx && WebMic.ctx.state === 'suspended') WebMic.ctx.resume();
    if (WebMic.queue.length < length) return 0;
    HEAPF32.set(WebMic.queue.splice(0, length), ptr >> 2);
    return length;
  },

  WebMicStop__deps: ['$WebMic'],
  WebMicStop: function () {
    if (WebMic.node) WebMic.node.disconnect();
    if (WebMic.stream) WebMic.stream.getTracks().forEach(function (t) { t.stop(); });
    if (WebMic.ctx) WebMic.ctx.close();
    WebMic.ctx = WebMic.stream = WebMic.node = null;
    WebMic.queue = [];
  }
});
