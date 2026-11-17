// 모바일 웹 진동 (T-029). PressLab/Haptics.cs 가 웹 빌드에서만 부른다.
// navigator.vibrate 가 없는 브라우저(iOS Safari · Firefox)와 아직 사용자가 누르지 않은 프레임에서는 아무것도 하지 않는다
// (Chrome 은 누르기 전의 진동을 막고 콘솔에 경고를 남기므로 미리 거른다). b · c 가 0 이면 한 번만 떤다.
mergeInto(LibraryManager.library, {
  JodalVibrate: function (a, b, c) {
    try {
      if (typeof navigator === 'undefined' || typeof navigator.vibrate !== 'function') return;
      if (navigator.userActivation && !navigator.userActivation.hasBeenActive) return;
      navigator.vibrate(c > 0 ? [a, b, c] : b > 0 ? [a, b] : a);
      window.jodalVibrations = (window.jodalVibrations || 0) + 1;   // 2층 확인용 횟수 (데스크톱 브라우저는 떨지 않으므로 이 수로 본다)
    } catch (e) {}
  }
});
