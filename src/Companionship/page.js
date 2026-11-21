// Companionship's web half. Runs in Root.html, the document every game page iframe sits in. Draws her panel and the
// click menu over the game, and puts a heart button with a count badge in the HUD's tool column. Talks to the plugin
// through Exiled's Toolkit's page API ("slmod|companionship|<verb>" over vuplex) and is driven by
// window.__slcompanionship.
(function () {
  if (window.__slcompanionship) return;

  window.__slcompanionship = {};
})();
