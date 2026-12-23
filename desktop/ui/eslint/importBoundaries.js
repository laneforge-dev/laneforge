import path from "node:path";

const sourceRoot = path.resolve(import.meta.dirname, "..", "src");

function areaOf(absolutePath) {
  const relative = path.relative(sourceRoot, absolutePath);
  if (relative.startsWith("..")) {
    return null;
  }

  const [top, second] = relative.split(path.sep);
  return top === "features" && second ? { layer: "features", feature: second } : { layer: top, feature: null };
}

function resolveImport(specifier, filename) {
  if (specifier.startsWith("@/")) {
    return path.join(sourceRoot, specifier.slice(2));
  }

  if (specifier.startsWith(".")) {
    return path.resolve(path.dirname(filename), specifier);
  }

  return null;
}

function violation(from, to) {
  if (!from || !to || to.layer !== "features") {
    return null;
  }

  if (from.layer === "features" && from.feature !== to.feature) {
    return `A feature must not import another feature (features/${from.feature} imports features/${to.feature}). Move the shared code to domain/ or components/, or inject it from app/.`;
  }

  if (from.layer === "state" || from.layer === "domain" || from.layer === "components") {
    return `${from.layer}/ must not import a feature (features/${to.feature}). Register handlers from the feature instead.`;
  }

  return null;
}

export const importBoundaries = {
  meta: { type: "problem", schema: [] },
  create(context) {
    const from = areaOf(path.resolve(context.filename));
    const check = (node) => {
      const specifier = node.source?.value;
      if (typeof specifier !== "string") {
        return;
      }

      const target = resolveImport(specifier, path.resolve(context.filename));
      const message = target ? violation(from, areaOf(target)) : null;
      if (message) {
        context.report({ node: node.source, message });
      }
    };

    return {
      ImportDeclaration: check,
      ExportNamedDeclaration: check,
      ExportAllDeclaration: check,
      ImportExpression: check
    };
  }
};

export const boundariesPlugin = { rules: { "import-boundaries": importBoundaries } };
