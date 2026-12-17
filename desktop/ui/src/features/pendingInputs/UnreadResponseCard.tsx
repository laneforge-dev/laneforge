import { agentLabel } from "../agentCatalog/agentCatalogStore";
import { useEffect, useId, useState, type Ref } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import type { AgentEvent, AgentSession } from "../../api/types/agents";
import { ClampedPreview } from "../../components/ClampedPreview";
import { MarkdownText } from "../../components/MarkdownText";
import { relativeTime } from "../../lib/format";
import { formatRoute } from "../../router/route";
import type { LaneEntry } from "../repositories/laneModel";
import { markAgentRead } from "../../state/actions";
import { loadResponseEvent } from "../../state/responseEvent";
import { responseExcerpt } from "./responseExcerpt";

interface UnreadResponseCardProps {
  session: AgentSession;
  lane: LaneEntry;
  headingRef?: Ref<HTMLHeadingElement>;
}

const excerptLength = 600;
const responsePreviewHeight = 120;

export function UnreadResponseCard({ session, lane, headingRef }: UnreadResponseCardProps) {
  const id = useId();
  const [response, setResponse] = useState<AgentEvent | null>(null);
  const [working, setWorking] = useState(false);
  const [error, setError] = useState("");
  const sequence = session.lastResponseSequence ?? null;
  const name = `${agentLabel(session.agentId)} finished a turn in ${lane.name}`;

  useEffect(() => {
    let current = true;
    void loadResponseEvent(session.id, sequence)
      .then((event) => current && setResponse(event))
      .catch(() => current && setResponse(null));
    return () => {
      current = false;
    };
  }, [session.id, sequence]);

  const markRead = async () => {
    setWorking(true);
    setError("");
    try {
      await markAgentRead(session.id);
    } catch (error) {
      setError(error instanceof Error ? error.message : "The response could not be marked as read.");
      setWorking(false);
    }
  };

  const completedAt = response?.createdAt ?? session.updatedAt;
  return (
    <article aria-labelledby={id} aria-busy={working} className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-3 rounded-[var(--r-md)] border border-line bg-surface p-4">
      <div className="flex flex-wrap items-center gap-2">
        <Badge variant="secondary" className="uppercase">Response ready</Badge>
        {session.kind === "Observed" && <Badge variant="secondary">Terminal</Badge>}
        <time className="ml-auto text-xs text-muted-foreground" dateTime={completedAt}>
          {relativeTime(completedAt)}
        </time>
      </div>
      <h3 ref={headingRef} id={id} tabIndex={-1} className="[overflow-wrap:anywhere]">
        {name}
      </h3>
      {response?.text && (
        <ClampedPreview maxHeight={responsePreviewHeight} moreLabel="Show more">
          <MarkdownText text={responseExcerpt(response.text, excerptLength, false)} />
        </ClampedPreview>
      )}
      {error && (
        <p role="alert" className="text-warn">
          {error}
        </p>
      )}
      <div className="flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">
        <Button type="button" variant="ghost" disabled={working} onClick={() => void markRead()}>
          Mark as read
        </Button>
        <Button asChild>
          <a href={formatRoute({ name: "session", id: session.id, ...(sequence === null ? {} : { event: sequence }) })}>Open response</a>
        </Button>
      </div>
    </article>
  );
}
